#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UIImage = UnityEngine.UI.Image;

/// <summary>
/// One-shot upgrade for the Loadout scene:
///   * Creates an upper "TopBar" panel mirroring the Upgrade scene.
///   * Reparents the existing BackButton into the bar (left side).
///   * Reparents the existing TitleText to the bar's center.
///   * Spawns a Coin label + value (right side) and wires LoadoutMenu.coinText.
///   * Wires LoadoutMenu.shipLevelText to the existing ShipLevelText GO.
/// Idempotent: re-running won't duplicate the bar; existing children get reused.
/// </summary>
public static class BuildLoadoutTopBar
{
    [MenuItem("AlterEgo/Build/Loadout Top Bar")]
    public static void Build()
    {
        const string scenePath = "Assets/Scenes/Loadout.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Canvas canvas = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            canvas = go.GetComponentInChildren<Canvas>();
            if (canvas != null) break;
        }
        if (canvas == null) { Debug.LogError("[BuildLoadoutTopBar] No Canvas. Aborting."); return; }

        var menu = Object.FindFirstObjectByType<LoadoutMenu>();
        if (menu == null)
        {
            Debug.LogError("[BuildLoadoutTopBar] No LoadoutMenu in scene. Aborting.");
            return;
        }

        // ── TopBar panel — exact pixel layout matching Upgrade scene ─────────
        // Upgrade ref: anchor(0,1)-(1,1), pivot(.5,1), pos(0,0), sizeDelta(0,100)
        var bar = canvas.transform.Find("TopBar") as RectTransform;
        if (bar == null)
        {
            var barGO = new GameObject("TopBar", typeof(RectTransform), typeof(UIImage));
            barGO.transform.SetParent(canvas.transform, false);
            bar = barGO.GetComponent<RectTransform>();
        }
        // Force pixel anchoring + color every run.
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot     = new Vector2(0.5f, 1f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta        = new Vector2(0f, 100f);
        var barImg = bar.GetComponent<UIImage>();
        if (barImg != null) barImg.color = new Color(0.12f, 0.13f, 0.18f, 1f);
        // Push to render in front of the page background.
        bar.SetAsLastSibling();

        // ── Reparent BackButton (left) — pixel layout matching Upgrade scene ─
        // Upgrade ref: anchor(0,.5) pivot(0,.5) pos(20,0) size(140,60) color(.25,.28,.36,1)
        var backButton = FindInScene<Button>(scene, "BackButton");
        if (backButton != null)
        {
            backButton.transform.SetParent(bar, false);
            var rt = (RectTransform)backButton.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot     = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(20f, 0f);
            rt.sizeDelta        = new Vector2(140f, 60f);

            // Re-tint the button image to the muted slate used in Upgrade.
            var bImg = backButton.GetComponent<UIImage>();
            if (bImg != null) bImg.color = new Color(0.25f, 0.28f, 0.36f, 1f);

            // Force the child label to match Upgrade exactly: text "BACK",
            // fontSize 28, white, no wrap, fills the button.
            foreach (var t in backButton.GetComponentsInChildren<TMP_Text>(true))
            {
                t.text                  = "BACK";
                t.color                 = Color.white;
                t.fontSize              = 28;
                t.alignment             = TextAlignmentOptions.Center;
                t.enableWordWrapping    = false;
                t.overflowMode          = TextOverflowModes.Overflow;
                var lrt = (RectTransform)t.transform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                EditorUtility.SetDirty(t);
            }
        }

        // ── Reparent TitleText (center) ──────────────────────────────────────
        var titleText = FindInScene<TMP_Text>(scene, "TitleText");
        if (titleText != null)
        {
            titleText.transform.SetParent(bar, false);
            var rt = (RectTransform)titleText.transform;
            rt.anchorMin = new Vector2(0.30f, 0.0f);
            rt.anchorMax = new Vector2(0.70f, 1.0f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            titleText.alignment = TextAlignmentOptions.Center;
            // Tone the title down to match the Upgrade scene's quiet aesthetic.
            titleText.color = new Color(0.85f, 0.87f, 0.92f, 1f);
            titleText.fontStyle = FontStyles.Bold;
            if (string.IsNullOrEmpty(titleText.text)) titleText.text = "LOADOUT";
        }

        // ── Coin display (right side) — pixel layout matching Upgrade scene ─
        // Destroy any prior CoinGroup so stale amber/translucent values can't leak.
        var stale = bar.Find("CoinGroup");
        if (stale != null) Object.DestroyImmediate(stale.gameObject);

        var groupGO = new GameObject("CoinGroup", typeof(RectTransform), typeof(UIImage));
        groupGO.transform.SetParent(bar, false);
        var coinGroup = groupGO.GetComponent<RectTransform>();
        coinGroup.anchorMin = coinGroup.anchorMax = new Vector2(1f, 0.5f);
        coinGroup.pivot     = new Vector2(1f, 0.5f);
        coinGroup.anchoredPosition = new Vector2(-20f, 0f);
        coinGroup.sizeDelta        = new Vector2(280f, 60f);
        groupGO.GetComponent<UIImage>().color = new Color(0.18f, 0.2f, 0.26f, 1f);

        // Upgrade's CoinLabel uses a muted gold (0.85, 0.85, 0.5) at fontSize 22.
        var coinLabel = EnsureTMPChild(coinGroup, "CoinLabel",
            new Vector2(0.05f, 0.0f), new Vector2(0.45f, 1.0f),
            "COIN", 22, TextAlignmentOptions.MidlineLeft,
            new Color(0.85f, 0.85f, 0.5f, 1f));

        var coinValue = EnsureTMPChild(coinGroup, "CoinValue",
            new Vector2(0.45f, 0.0f), new Vector2(0.95f, 1.0f),
            "0", 28, TextAlignmentOptions.MidlineRight, Color.white);

        EditorUtility.SetDirty(coinLabel);
        EditorUtility.SetDirty(coinValue);

        // ── Wire LoadoutMenu serialized fields ───────────────────────────────
        var so = new SerializedObject(menu);
        SetRef(so, "coinText", coinValue);

        // Auto-wire shipLevelText to existing ShipLevelText GameObject if present.
        var shipLevel = FindInScene<TMP_Text>(scene, "ShipLevelText");
        if (shipLevel != null) SetRef(so, "shipLevelText", shipLevel);

        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[BuildLoadoutTopBar] Done. " +
                  $"Back={(backButton != null ? "ok" : "missing")}, " +
                  $"Title={(titleText != null ? "ok" : "missing")}, " +
                  $"Coin wired, ShipLevel={(shipLevel != null ? "wired" : "not found in scene")}.");
    }

    private static T FindInScene<T>(Scene scene, string goName) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<T>(true))
                if (c.gameObject.name == goName) return c;
        }
        return null;
    }

    private static TMP_Text EnsureTMPChild(RectTransform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax,
        string defaultText, int fontSize, TextAlignmentOptions align, Color color)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<TMP_Text>();

        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color;
        return tmp;
    }

    private static void SetRef(SerializedObject so, string field, Object value)
    {
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[BuildLoadoutTopBar] Field '{field}' not found."); return; }
        p.objectReferenceValue = value;
    }
}
#endif
