using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static persistence service for the <see cref="PlayerProfile"/>.
///
/// JSON blob in PlayerPrefs at <see cref="SaveKey"/>. Lazy-loaded on first
/// access to <see cref="Current"/>. Mutators update the in-memory profile and
/// flush by calling <see cref="Save"/> (or set <see cref="AutoSaveOnChange"/>
/// to true to flush automatically — default).
///
/// Side cache: dictionaries rebuilt from the serialized lists for fast lookup.
/// Modify via the helper methods (<see cref="SetNodeLevel"/>, etc.) to keep
/// list and dictionary in sync.
///
/// Events fire after a successful change so UI widgets (currency display,
/// skill-tree screen) can refresh without polling.
///
/// Step 4 wires coin only. Skill-tree / XP / stars helpers exist as
/// stable public API but won't be called until later steps.
/// </summary>
public static class PlayerProfileService
{
    public const string SaveKey = "alterego_profile_v1";

    public static bool AutoSaveOnChange = true;

    /// <summary>Fires after coin balance changes (passes new total).</summary>
    public static event System.Action<int> OnCoinChanged;

    /// <summary>Fires after a node level changes.</summary>
    public static event System.Action<string, int> OnNodeLevelChanged;

    /// <summary>Fires after a ship's XP/level changes.</summary>
    public static event System.Action<int> OnShipProgressChanged;

    /// <summary>Fires after stage stars improve (only on improvement).</summary>
    public static event System.Action<int, int> OnStageStarsChanged;

    private static PlayerProfile _current;
    private static Dictionary<string, int> _nodeLevelLookup;
    private static Dictionary<int, PlayerProfile.ShipProgressEntry> _shipLookup;
    private static Dictionary<int, int> _stageStarsLookup;

    /// <summary>Lazy-loaded profile. Always non-null after first access.</summary>
    public static PlayerProfile Current
    {
        get
        {
            if (_current == null) Load();
            return _current;
        }
    }

    // ── Load / Save ─────────────────────────────────────────────────────────

    public static void Load()
    {
        var json = PlayerPrefs.GetString(SaveKey, null);
        if (string.IsNullOrEmpty(json))
        {
            _current = new PlayerProfile();
        }
        else
        {
            try
            {
                _current = JsonUtility.FromJson<PlayerProfile>(json);
                if (_current == null) _current = new PlayerProfile();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[PlayerProfileService] Failed to parse profile JSON, resetting. {e.Message}");
                _current = new PlayerProfile();
            }
        }

        // Future migrations live here — keyed off _current.schemaVersion.
        if (_current.schemaVersion < PlayerProfile.CurrentSchemaVersion)
        {
            // No migrations yet (we're at v1). When v2 lands, transform fields here.
            _current.schemaVersion = PlayerProfile.CurrentSchemaVersion;
        }

        RebuildCaches();
    }

    public static void Save()
    {
        if (_current == null) return;
        var json = JsonUtility.ToJson(_current);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    /// <summary>Wipe and start over. Used by reset/dev tools, NOT regular gameplay.</summary>
    public static void ResetProfile()
    {
        _current = new PlayerProfile();
        RebuildCaches();
        Save();
        OnCoinChanged?.Invoke(0);
    }

    // ── Coin ────────────────────────────────────────────────────────────────

    public static int Coin => Current.coin;

    public static void AddCoin(int amount)
    {
        if (amount == 0) return;
        Current.coin = Mathf.Max(0, Current.coin + amount);
        if (AutoSaveOnChange) Save();
        OnCoinChanged?.Invoke(Current.coin);
    }

    public static bool TrySpendCoin(int cost)
    {
        if (cost < 0) return false;
        if (Current.coin < cost) return false;
        Current.coin -= cost;
        if (AutoSaveOnChange) Save();
        OnCoinChanged?.Invoke(Current.coin);
        return true;
    }

    // ── Node levels (skill tree — used in Step 6) ───────────────────────────

    public static int GetNodeLevel(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return 0;
        _ = Current; // ensure Load()/RebuildCaches() ran before touching the lookup
        return _nodeLevelLookup.TryGetValue(nodeId, out var lvl) ? lvl : 0;
    }

    public static void SetNodeLevel(string nodeId, int level)
    {
        if (string.IsNullOrEmpty(nodeId)) return;
        level = Mathf.Max(0, level);
        _nodeLevelLookup[nodeId] = level;

        // Sync into the serialized list.
        bool found = false;
        for (int i = 0; i < Current.nodeLevels.Count; i++)
        {
            if (Current.nodeLevels[i].nodeId == nodeId)
            {
                Current.nodeLevels[i] = new PlayerProfile.NodeLevelEntry { nodeId = nodeId, level = level };
                found = true;
                break;
            }
        }
        if (!found)
            Current.nodeLevels.Add(new PlayerProfile.NodeLevelEntry { nodeId = nodeId, level = level });

        if (AutoSaveOnChange) Save();
        OnNodeLevelChanged?.Invoke(nodeId, level);
    }

    // ── Ship progress (XP/level — used in Step 8) ───────────────────────────

    public static PlayerProfile.ShipProgressEntry GetShipProgress(int shipId)
    {
        _ = Current;
        return _shipLookup.TryGetValue(shipId, out var entry)
            ? entry
            : new PlayerProfile.ShipProgressEntry { shipId = shipId, level = 1, xp = 0 };
    }

    /// <summary>
    /// Award <paramref name="xpAmount"/> to a ship and roll level-ups via
    /// <see cref="ShipXpCalculator"/>. Returns the number of levels gained
    /// (0 if none / capped). Fires <see cref="OnShipProgressChanged"/> if anything
    /// actually changed. Safe to call with non-positive xp (no-op).
    /// </summary>
    public static int AddShipXp(int shipId, int xpAmount)
    {
        if (xpAmount <= 0) return 0;
        var entry = GetShipProgress(shipId);
        int prevLevel = entry.level < 1 ? 1 : entry.level;
        var (newLevel, newXp) = ShipXpCalculator.ApplyXp(prevLevel, entry.xp, xpAmount);
        if (newLevel == prevLevel && newXp == entry.xp) return 0;
        SetShipProgress(shipId, newLevel, newXp);
        return newLevel - prevLevel;
    }

    public static void SetShipProgress(int shipId, int level, int xp)
    {
        var entry = new PlayerProfile.ShipProgressEntry
        {
            shipId = shipId,
            level = Mathf.Max(1, level),
            xp = Mathf.Max(0, xp),
        };
        _shipLookup[shipId] = entry;

        bool found = false;
        for (int i = 0; i < Current.shipProgress.Count; i++)
        {
            if (Current.shipProgress[i].shipId == shipId)
            {
                Current.shipProgress[i] = entry;
                found = true;
                break;
            }
        }
        if (!found)
            Current.shipProgress.Add(entry);

        if (AutoSaveOnChange) Save();
        OnShipProgressChanged?.Invoke(shipId);
    }

    // ── Stage stars (used in Step 5) ────────────────────────────────────────

    public static int GetStageStars(int stageId)
    {
        _ = Current;
        return _stageStarsLookup.TryGetValue(stageId, out var s) ? s : 0;
    }

    /// <summary>Updates only if newStars is greater than current. Returns true if improved.</summary>
    public static bool TryImproveStageStars(int stageId, int newStars)
    {
        newStars = Mathf.Clamp(newStars, 0, 3);
        int prev = GetStageStars(stageId);
        if (newStars <= prev) return false;

        _stageStarsLookup[stageId] = newStars;

        bool found = false;
        for (int i = 0; i < Current.stageStars.Count; i++)
        {
            if (Current.stageStars[i].stageId == stageId)
            {
                Current.stageStars[i] = new PlayerProfile.StageStarsEntry { stageId = stageId, stars = newStars };
                found = true;
                break;
            }
        }
        if (!found)
            Current.stageStars.Add(new PlayerProfile.StageStarsEntry { stageId = stageId, stars = newStars });

        if (AutoSaveOnChange) Save();
        OnStageStarsChanged?.Invoke(stageId, newStars);
        return true;
    }

    // ── Internals ───────────────────────────────────────────────────────────

    private static void RebuildCaches()
    {
        _nodeLevelLookup = new Dictionary<string, int>();
        foreach (var n in _current.nodeLevels)
            if (!string.IsNullOrEmpty(n.nodeId)) _nodeLevelLookup[n.nodeId] = n.level;

        _shipLookup = new Dictionary<int, PlayerProfile.ShipProgressEntry>();
        foreach (var s in _current.shipProgress) _shipLookup[s.shipId] = s;

        _stageStarsLookup = new Dictionary<int, int>();
        foreach (var s in _current.stageStars) _stageStarsLookup[s.stageId] = s.stars;
    }
}
