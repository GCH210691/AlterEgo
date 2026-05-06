using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scene bootstrap for the gameplay scene.
///
/// Responsibilities:
///   * Activate the ship the player chose in the menu.
///   * Hand UI hooks (skill buttons, hold-fire, ammo display) to that ship's <see cref="ShipLoadout"/>
///     so this script never has to know which specific ship is active.
///   * Wire the universal buttons (EMP/Skill, Dash, Parry) to the matching components on the ship.
///   * Kick off Stage or Endless mode flow.
///
/// Adding a new ship: write a new ShipLoadout subclass, attach it to the new ship prefab, drop the
/// prefab into the <c>shipObjects</c> array. No changes to this file needed.
/// </summary>
public class GameplaySceneBootstrap : MonoBehaviour
{
    [Header("Ship Objects")]
    [Tooltip("Index 0 = Ship 1, Index 1 = Ship 2, etc. Order must match ShipDefinition.shipId - 1.")]
    [SerializeField] private GameObject[] shipObjects;

    [Header("Skill Buttons (always visible — labels & onClick swap per ship)")]
    [SerializeField] private Button   skill1Button;
    [SerializeField] private Button   skill2Button;
    [SerializeField] private TMP_Text skill1Label;
    [SerializeField] private TMP_Text skill2Label;
    [Tooltip("AmmunitionText child of Skill1 — toggled per ship via ShipLoadout.ShowAmmoDisplay.")]
    [SerializeField] private GameObject ammunitionDisplay;

    [Header("Universal Buttons (rewired to active ship each load)")]
    [SerializeField] private Button skillButton;   // EMP / Shield etc.
    [SerializeField] private Button dashButton;
    [SerializeField] private Button parryButton;

    [Header("Camera")]
    [SerializeField] private CameraFollowPlayer cameraFollow;

    [Header("Stage Mode")]
    [SerializeField] private StageFlowManager stageFlowManager;

    [Header("Endless Mode")]
    [SerializeField] private EnemyWaveLoopSpawner waveLoopSpawner;
    [SerializeField] private EndlessScoreTracker  endlessScoreTracker;

    [Header("Optional UI")]
    [SerializeField] private TMP_Text stageNameText;

    [Header("Skill Trees")]
    [Tooltip("One SkillTreeDefinition per ship. Index must match ShipDefinition.shipId - 1.")]
    [SerializeField] private SkillTreeDefinition[] shipSkillTrees;

    private ShipLoadout activeLoadout;

    private void Start()
    {
        GameObject activeShip = ActivateSelectedShip();

        if (activeShip != null)
            activeLoadout = activeShip.GetComponent<ShipLoadout>();

        if (stageFlowManager == null) stageFlowManager = FindObjectOfType<StageFlowManager>();
        if (waveLoopSpawner  == null) waveLoopSpawner  = FindObjectOfType<EnemyWaveLoopSpawner>();

        // Hand UI to the active loadout, then apply any menu-pre-selected weapon state.
        if (activeLoadout != null)
        {
            activeLoadout.BindHud(skill1Label, skill2Label, ammunitionDisplay);
            activeLoadout.ApplyDefaultLoadout();

            // Apply unlocked skill-tree nodes for this ship.
            int shipId = GameSession.SelectedShip != null ? GameSession.SelectedShip.shipId : 1;
            SkillTreeDefinition tree = FindTreeForShip(shipId);
            SkillTreeRunner.Apply(tree, activeLoadout);
        }
        else if (activeShip != null)
        {
            Debug.LogWarning($"GameplaySceneBootstrap: '{activeShip.name}' has no ShipLoadout component.");
        }

        // ── Endless mode ──
        if (GameSession.IsEndlessMode)
        {
            if (stageFlowManager != null) stageFlowManager.gameObject.SetActive(false);

            if (waveLoopSpawner != null)
            {
                waveLoopSpawner.ResetSpawnerCount();
                waveLoopSpawner.StartSpawning();
            }

            if (endlessScoreTracker != null) endlessScoreTracker.StartTracking();
            if (stageNameText       != null) stageNameText.text = "ENDLESS";
            return;
        }

        // ── Stage mode ──
        if (GameSession.SelectedStage == null)
        {
            Debug.LogWarning("GameplaySceneBootstrap: No stage selected.");
            return;
        }

        if (stageFlowManager != null) stageFlowManager.ConfigureStage(GameSession.SelectedStage);
        if (stageNameText    != null) stageNameText.text = GameSession.SelectedStage.stageName;
        if (stageFlowManager != null) stageFlowManager.StartStage();
    }

    private SkillTreeDefinition FindTreeForShip(int shipId)
    {
        if (shipSkillTrees == null) return null;
        for (int i = 0; i < shipSkillTrees.Length; i++)
        {
            if (shipSkillTrees[i] != null && shipSkillTrees[i].shipId == shipId)
                return shipSkillTrees[i];
        }
        return null;
    }

    // ───────────────────────────────────────────────────────────────
    private GameObject ActivateSelectedShip()
    {
        int shipId      = GameSession.SelectedShip != null ? GameSession.SelectedShip.shipId : 1;
        int targetIndex = Mathf.Clamp(shipId - 1, 0, shipObjects != null ? shipObjects.Length - 1 : 0);

        GameObject activeShip = null;

        if (shipObjects != null)
        {
            for (int i = 0; i < shipObjects.Length; i++)
            {
                if (shipObjects[i] == null) continue;
                bool active = (i == targetIndex);
                shipObjects[i].SetActive(active);
                if (active) activeShip = shipObjects[i];
            }
        }

        if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollowPlayer>();
        if (cameraFollow != null && activeShip != null)
            cameraFollow.target = activeShip.transform;

        // Hold-fire button is now ship-agnostic — point it at the loadout.
        var loadout = activeShip != null ? activeShip.GetComponent<ShipLoadout>() : null;
        var holdFire = FindObjectOfType<HoldFireButton>();
        if (holdFire != null) holdFire.SetLoadout(loadout);

        // Skill 1/2 buttons: pure delegation, no per-ship branching.
        if (skill1Button != null)
        {
            skill1Button.onClick.RemoveAllListeners();
            if (loadout != null) skill1Button.onClick.AddListener(() => loadout.TrySkill1());
        }
        if (skill2Button != null)
        {
            skill2Button.onClick.RemoveAllListeners();
            if (loadout != null) skill2Button.onClick.AddListener(() => loadout.TrySkill2());
        }

        RewireUniversalButtons(activeShip);
        return activeShip;
    }

    /// <summary>
    /// Points the EMP/Skill, Dash, and Parry buttons at the active ship's components.
    /// These buttons have NO persistent listeners in the inspector — all wiring is done
    /// here at runtime so any ship works correctly.
    /// </summary>
    private void RewireUniversalButtons(GameObject activeShip)
    {
        if (activeShip == null) return;

        var sc    = activeShip.GetComponent<PlayerSkillController>();
        var dash  = activeShip.GetComponent<PlayerDashController>();
        var parry = activeShip.GetComponent<PlayerParryController>();

        if (skillButton != null)
        {
            skillButton.onClick.RemoveAllListeners();
            if (sc != null) skillButton.onClick.AddListener(() => sc.TryUseSkill());
        }

        if (dashButton != null)
        {
            dashButton.onClick.RemoveAllListeners();
            if (dash != null) dashButton.onClick.AddListener(() => dash.TryDash());
        }

        if (parryButton != null)
        {
            // Parry uses an EventTrigger (PointerDown) instead of Button.onClick when present.
            var et = parryButton.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (et != null)
            {
                et.triggers.Clear();
                if (parry != null)
                {
                    var entry = new UnityEngine.EventSystems.EventTrigger.Entry
                    {
                        eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown
                    };
                    entry.callback.AddListener(_ => parry.TryStartParry());
                    et.triggers.Add(entry);
                }
            }
            else
            {
                parryButton.onClick.RemoveAllListeners();
                if (parry != null) parryButton.onClick.AddListener(() => parry.TryStartParry());
            }
        }
    }
}
