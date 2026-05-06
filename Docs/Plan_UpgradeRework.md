# Upgrade System Rework — Design Plan

> **Status:** Design only. No code changes yet.
> Last updated: M9 planning session.
>
> **Scope:** This plan covers four interlocking features.
> 1. **Skill Tree** per ship
> 2. **Currency** for buying upgrades, unlocking nodes, and ship level-up
> 3. **In-run upgrade picker** rework (replaces "every 5 waves" random buff) — must be ship-aware
> 4. **Stage Result Screen** with stats, star rating, currency reward
>
> **Constraints / assumptions:**
> - Project is single-player Android shooter, two ships now (Player1, Player2), third planned.
> - Ships use `ShipLoadout` polymorphism (added in last refactor). Anything ship-specific must hang off that, not a `shipId` switch.
> - Existing persistence is `PlayerPrefs` only. Keeping that for now (no cloud, no encrypted save). One JSON blob in PlayerPrefs is fine for MVP.
> - User will fill *content* (specific upgrade nodes, costs, buff values) later. This plan only fixes the *structure* so adding content is data work, not code work.

---

## 1. Current state (audit summary)

| File | Role | Problem |
|---|---|---|
| `Scripts/Upgrades/RunUpgradeManager.cs` | Hardcoded enum + switch over 7 upgrade types. Holds direct refs to `PlayerWeaponManager` and `PlayerHealth`. | Ship-blind. Laser buffs silently no-op on Ship 2. Adding a new upgrade = touching the enum, the switch, and inspector data. |
| `Scripts/Upgrades/UpgradeOptionUI.cs` | UI card for one of three random choices. | OK. Reusable as-is. |
| `Scripts/Menu/StageFlowManager.cs:94-102` | Triggers `ShowRandomChoices()` every N waves. | OK structurally; just calls into the manager. |
| `Scripts/Menu/StageDefinition.cs` | ScriptableObject: waves, boss, metadata. | Missing: star-rating thresholds (clear time, no-hit, etc.), currency reward payload. |
| `Scripts/Menu/GameSession.cs` | Static; persists `HighestUnlockedStage` only. | No currency, no per-ship state, no profile. |
| `Scripts/Endless/EndlessScoreTracker.cs` | Persists endless high score. | Pattern reusable for other persisted stats. |
| `Scripts/Ships/ShipDefinition.cs` | Per-ship metadata. | Needs to grow: skill tree asset, base stats, level scaling. |

---

## 2. Architectural pillars

Everything in this plan rests on four core types. **Get these right and content becomes a data-only problem.**

### 2.1 `UpgradeEffect` (ScriptableObject base class)
Abstract `ScriptableObject` with one method: `void Apply(ShipLoadout loadout)`. Each concrete subclass knows how to mutate one specific aspect of one ship. Examples (subclasses, not data instances):

- `LaserAmmoRegenEffect`            (Ship 1 only — tries `loadout as Ship1Loadout`)
- `LaserDamageEffect`               (Ship 1 only)
- `ProjectileCooldownEffect`        (Ship 1 only)
- `TrackingTurnSpeedEffect`         (Ship 2 only)
- `HeavyShotCooldownEffect`         (Ship 2 only)
- `FireRateBoostDurationEffect`     (Ship 2 only)
- `MaxHpEffect`                     (universal — works on any ship via `PlayerHealth`)
- `HealEffect`                      (universal)
- `DashCooldownEffect`              (universal)
- `ParryWindowEffect`               (universal)

Each subclass is one `.cs` file (~15 lines). Data instances live as `.asset` files. To add a new effect type: write a new subclass file, never touch existing ones.

**Why ScriptableObject not enum+switch:** lets `Apply()` be polymorphic, gives each effect its own inspector with appropriate fields (a "+regen rate" effect just has a `float`, a "+max ammo +heal half" effect can compose), and lets effects declare their own ship compatibility.

```csharp
public abstract class UpgradeEffect : ScriptableObject
{
    public string title;
    [TextArea] public string description;
    public Sprite icon;

    /// <summary>Returns false if this effect doesn't make sense for the given ship
    /// (e.g. laser buff on Ship 2). The picker filters with this.</summary>
    public abstract bool IsCompatible(ShipLoadout loadout);

    /// <summary>Mutates the ship's stats. Called once at apply time.</summary>
    public abstract void Apply(ShipLoadout loadout);
}
```

### 2.2 `UpgradeNode` (ScriptableObject — a skill-tree node)
Wraps an `UpgradeEffect` with skill-tree metadata: cost, prerequisites, max level (for stackable nodes), and the ship/category it belongs to.

```csharp
[CreateAssetMenu(menuName = "Upgrades/Upgrade Node")]
public class UpgradeNode : ScriptableObject
{
    public string nodeId;                  // stable string ID for save data
    public UpgradeEffect effect;           // what it does
    public int costPerLevel = 100;
    public int maxLevel = 1;               // 1 = single unlock; >1 = stackable
    public UpgradeNode[] prerequisites;    // must be at level >=1 to unlock
    public ShipDefinition restrictToShip;  // null = universal; else only this ship
    public Vector2 treePosition;           // for the tree UI layout
}
```

`nodeId` (string, not enum) is the persistence key. New nodes don't break old saves.

### 2.3 `UpgradeTree` (ScriptableObject — a ship's skill tree)
Just a list of nodes, owned by a `ShipDefinition`. The tree structure is implied by each node's `prerequisites`. Universal nodes (Max HP, Heal, etc.) live in a separate shared `UpgradeTree` asset so they're not duplicated.

```csharp
[CreateAssetMenu(menuName = "Upgrades/Upgrade Tree")]
public class UpgradeTree : ScriptableObject
{
    public UpgradeNode[] nodes;
}
```

`ShipDefinition` gets one new field: `public UpgradeTree shipTree;` (universal tree is referenced separately by `PlayerProfile`).

### 2.4 `PlayerProfile` (persistent data)
Single JSON blob in PlayerPrefs. Holds everything that should survive between runs.

```csharp
[Serializable]
public class PlayerProfile
{
    public int currency;
    public Dictionary<string, int> nodeLevels = new();   // nodeId → unlocked level
    public Dictionary<string, int> shipLevels = new();   // shipId → ship level
    public Dictionary<string, int> shipXP = new();       // shipId → XP toward next level
    public int highestUnlockedStage = 1;
    public int endlessHighScore;
    public Dictionary<string, int> stageStars = new();   // stageId → best star count
}
```

Static facade `PlayerProfileService` handles load/save/get/set. PlayerPrefs key is one string `"alterego_profile_v1"` (the `_v1` lets us migrate later by detecting an older blob and remapping). Auto-save on currency/level changes; throttle to at most every 1s to avoid hammering PlayerPrefs.

`GameSession` keeps non-persistent runtime state (selected stage, in-endless-mode flag). `PlayerProfileService` owns persistent state. **Don't merge them** — different lifetimes.

---

## 3. Feature-by-feature plan

### 3.1 In-run upgrade picker (replaces RunUpgradeManager)

**Trigger:** `StageFlowManager` calls `runUpgradePicker.Offer()` every N waves. Same hook as today (line 94-102), no flow change.

**New `RunUpgradePicker` (replaces RunUpgradeManager):**
- Takes the active `ShipLoadout`, the ship's `UpgradeTree`, the universal `UpgradeTree`, and the `PlayerProfile`.
- Builds a candidate pool: each `UpgradeNode` where
  - `effect.IsCompatible(loadout) == true`
  - prerequisites are met *in the current run* (see "in-run vs persistent" below)
  - current in-run stack count < `maxLevel`
- Picks 3 random unique candidates, shows the existing UI (`UpgradeOptionUI` is reused), applies the chosen one's effect to the loadout.
- **Does NOT spend persistent currency** — these are temporary in-run upgrades. They reset every run.

**Critical design decision: in-run vs persistent upgrades.**
There are two upgrade systems that share the *same effect catalog* but differ in how they're earned and how long they last:

| | In-run picker (every N waves) | Skill tree (between runs) |
|---|---|---|
| Cost | Free (you earned it by surviving) | Currency |
| Persistence | Lost when run ends | Permanent |
| Pool | Same effects, ship-filtered | Same effects, gated by tree prereqs |
| Where applied | `RunUpgradePicker.Offer()` → `effect.Apply(loadout)` | At ship spawn in `GameplaySceneBootstrap` |

Same `UpgradeEffect` subclasses get reused for both. That's the payoff of the polymorphic design.

**Open question (defer to content phase):** should in-run picks be drawn from nodes the player has already unlocked in the tree (so the tree gates *both* permanent power and in-run variety), or always from the full catalog? Recommendation: **full catalog for in-run picks**, tree gates only persistent power. Otherwise early-game runs feel barren. Easy to flip later — it's one boolean in the picker.

**Files:**
- DELETE: `Scripts/Upgrades/RunUpgradeManager.cs`, `Scripts/Upgrades/UpgradeType.cs` (the enum). Migrate the 7 hardcoded upgrades into ScriptableObject `.asset` files.
- ADD: `Scripts/Upgrades/UpgradeEffect.cs` (abstract base) and one file per concrete effect (~10 files for current 7 + universal additions).
- ADD: `Scripts/Upgrades/UpgradeNode.cs`, `Scripts/Upgrades/UpgradeTree.cs`.
- ADD: `Scripts/Upgrades/RunUpgradePicker.cs` (~80 lines).
- KEEP: `Scripts/Upgrades/UpgradeOptionUI.cs` (just retarget it from `UpgradeDefinition` to `UpgradeNode`).
- MODIFY: `StageFlowManager` — change one type name (`RunUpgradeManager` → `RunUpgradePicker`).

### 3.2 Skill tree per ship (between-run upgrades)

**Where:** New scene `SkillTree` (or panel inside main menu). Layout driven by `UpgradeNode.treePosition`.

**Components:**
- `SkillTreeView` — root panel. Takes a `ShipDefinition`, reads its `UpgradeTree`, instantiates one `SkillNodeUI` per node.
- `SkillNodeUI` — one button per node. Shows icon, current level / max level, cost. State-tinted (locked / available / maxed).
- `SkillTreeController` — handles purchase: checks currency, prereqs, max level → debits `PlayerProfile.currency`, increments `nodeLevels[nodeId]`, refreshes view.
- `SkillTreeConnections` — draws lines between nodes based on `prerequisites`. Use Unity UI `Image` rect drawing for MVP; later upgrade to mesh lines if desired.

**Tree state machine per node:**
- `Locked` — prereqs not met (lines to it are dim).
- `Available` — prereqs met, level < maxLevel, currency sufficient → highlighted.
- `AvailableButPoor` — same, but not enough currency → highlighted but click denied with a "not enough" sound.
- `MaxLevel` — fully invested → ticked icon.

**Application of permanent upgrades at run start:**
`GameplaySceneBootstrap.Start()` already activates the ship and calls `loadout.ApplyDefaultLoadout()`. Add right after:
```csharp
PlayerProfileService.ApplyAllPermanentUpgrades(loadout);
```
which iterates every node in (ship tree + universal tree), checks `nodeLevels[nodeId]`, and calls `effect.Apply(loadout)` once per stack level.

**One subtle thing:** some effects are additive (`+5 max HP`), some are multiplicative (`×0.85 cooldown`). Both work fine with the "call Apply N times" model as long as each `Apply` mutates by a *constant* delta. If you need percentage-of-base, the effect should snapshot the base on first apply — make this `UpgradeEffect`'s problem, not the picker's.

### 3.3 Currency

Three sources, one sink (skill tree purchases).

**Sources:**
1. **Stage clear reward** — fixed by `StageDefinition.currencyReward` (new field) plus a star-rating bonus (1 star = ×1.0, 2 = ×1.5, 3 = ×2.0).
2. **Endless mode** — a per-wave drip: `currency += wavesCleared * endlessCurrencyPerWave`. Tunable in a `BalanceConfig` scriptable singleton.
3. **First-time stage clear** — one-shot bonus the first time a stage gets ≥1 star. Stored in `PlayerProfile.stageStars`; if the entry is new or rises, grant the diff.

**Sink:** skill tree purchases (3.2).

**No cap on currency.** No expiration. Simple int.

**Display:** small currency widget in main menu, skill tree, and result screen. Component `CurrencyDisplay` reads from `PlayerProfileService` and listens for change events.

### 3.4 Ship level-up

Each ship has independent XP & level. Ship XP comes from kills + stage clears *while flying that ship*.

**`ShipDefinition` adds:**
```csharp
public int xpPerLevel = 100;        // base; can be a curve later
public float xpCurveMultiplier = 1.5f; // levelN cost = base × mult^(N-1)
```

**Effect of leveling:** unlocks higher tiers of the skill tree. `UpgradeNode` gets a `requiredShipLevel` int. The skill tree view shows level-locked nodes as a separate state (`LockedByLevel`). This is a **soft gate that doesn't waste node design** — the same node can be unlocked at level 1 with prereqs, or at level 5 with prereqs, depending on tuning.

**Ship XP UI** — small bar on the ship-select screen and on the result screen.

**Where XP is granted:**
- `EnemyHealth.Die()` already exists somewhere. Hook it: `PlayerProfileService.AddShipXP(activeShipId, enemyDef.xpReward)`. (You'll add `xpReward` to enemy definitions later — for MVP, a flat `1` per kill is fine and the field can be added when content design matures.)
- `StageFlowManager.StageClear()` grants a flat `stageDefinition.shipXpReward`.

### 3.5 Stage result screen

**New scene** (or panel — scene is simpler given existing `resultSceneName = "Result"` already wired up). Already configured in `StageFlowManager` — just need to populate it with real data.

**Stats to display:**
- Star count (1–3, big animated)
- Stage name
- Time taken
- Enemies killed (total) and breakdown (regular / elites if you have tags)
- Damage taken
- Boss clear time
- Currency earned (with breakdown: base + star bonus + first-clear bonus)
- Ship XP gained, with progress bar animation
- "CONTINUE" button → main menu; "RETRY" → reload stage

**Stat collection:**
A `StageRunStats` MonoBehaviour lives in the gameplay scene from start. It listens to global events and accumulates counters:
- `EnemyHealth.OnEnemyDied` (need to add this event if it doesn't exist) → `enemiesKilled++`
- `PlayerHealth.OnDamageTaken` → `damageTaken += amount`
- `Time.timeAsDouble` snapshots at stage start / boss start / stage end → derived times.
- `Boss1Controller.OnBossDied` (already exists) → boss kill timestamp.

When the stage clears, `StageFlowManager.StageClear()` populates a static `StageRunStats.Final` blob and triggers scene load. The Result scene reads it.

**Star calculation** (in `StageDefinition`, tunable per stage):
```csharp
[System.Serializable]
public class StarThresholds
{
    public float threeStarMaxTimeSeconds;   // clear under this = 3-star contribution
    public int   twoStarMaxDamageTaken;     // less than this damage = 2-star contribution
    // Star count = base 1 (clear) + 1 if speed met + 1 if no-hit-ish met
}
```
Final stars = sum of bonus conditions met (capped at 3, min 1 on clear). Result screen tints failed conditions red, met ones gold.

**Currency reward formula:**
```
reward = stageDef.currencyReward × starMultiplier
       + (firstClearBonus if stars went from 0 → ≥1)
       + (improvementBonus if stars exceeded previous best)
```
All in a `StageRewardCalculator` static so the rules are in one file.

**Persistence updates on result scene entry:**
1. `PlayerProfileService.AddCurrency(reward)`
2. `PlayerProfileService.RecordStageStars(stageId, newStars)` (only writes if higher)
3. `PlayerProfileService.AddShipXP(shipId, xpGained)` — handles level-up internally
4. `PlayerProfileService.Save()`

---

## 4. Folder structure (proposed)

```
Assets/
  Scripts/
    Profile/
      PlayerProfile.cs             [data class, serializable]
      PlayerProfileService.cs      [static facade — load/save/get/set/events]
      BalanceConfig.cs             [SO singleton: currency rates, XP curves]
    Upgrades/
      UpgradeEffect.cs             [abstract SO base]
      Effects/                     [one file per concrete subclass]
        Universal/
          MaxHpEffect.cs
          HealEffect.cs
          DashCooldownEffect.cs
          ParryWindowEffect.cs
        Ship1/
          LaserDamageEffect.cs
          LaserAmmoRegenEffect.cs
          LaserMaxAmmoEffect.cs
          LaserCooldownEffect.cs
          ProjectileCooldownEffect.cs
        Ship2/
          TrackingTurnSpeedEffect.cs
          HeavyShotCooldownEffect.cs
          FireRateBoostDurationEffect.cs
      UpgradeNode.cs               [SO: effect + cost + prereqs + level]
      UpgradeTree.cs               [SO: array of nodes]
      RunUpgradePicker.cs          [in-run picker, replaces RunUpgradeManager]
      UpgradeOptionUI.cs           [retarget to UpgradeNode]
    SkillTree/
      SkillTreeView.cs
      SkillNodeUI.cs
      SkillTreeController.cs
      SkillTreeConnections.cs
    Stage/
      StageDefinition.cs           [extend with rewards + thresholds]
      StageFlowManager.cs          [hook RunUpgradePicker, StageRunStats]
      StageRunStats.cs             [stat collector — runtime only]
      StageRewardCalculator.cs     [pure functions]
    Result/
      ResultSceneController.cs
      StarRatingDisplay.cs
      CurrencyRewardDisplay.cs
      ShipXpProgressDisplay.cs
  ScriptableObjects/
    Upgrades/
      Effects/                     [.asset instances of effects, mirror Scripts/Effects/ tree]
      Nodes/Ship1/, Nodes/Ship2/, Nodes/Universal/
      Trees/                       [Ship1Tree.asset, Ship2Tree.asset, UniversalTree.asset]
    Balance/
      BalanceConfig.asset
```

---

## 5. Implementation order

Each step is independently testable; we can stop after any one and the game still works.

1. **`UpgradeEffect` + `UpgradeNode` + 1 sample effect.**
   Just compile. Don't wire anything yet. Validates the architecture in isolation.

2. **Migrate the 7 existing buffs** into `UpgradeEffect` subclasses + `.asset` instances. Build a placeholder `UpgradeTree.asset` containing all of them.

3. **Replace `RunUpgradeManager` with `RunUpgradePicker`.**
   Repoint `StageFlowManager`. Verify ship-aware filtering: kill the body of Ship 1's loadout in editor, run as Ship 2, confirm laser buffs don't appear.

4. **`PlayerProfile` + `PlayerProfileService`** with currency only (no skill tree purchases yet). Add a debug command to grant currency. Verify save/load.

5. **Stage result scene.** Hook `StageRunStats`. Implement stars + currency reward. Verify currency persists.

6. **Skill tree UI + persistence.** Single ship first. Use a hand-built tree with 4-5 nodes. Verify purchase, prereqs, level cap, save/load.

7. **`PlayerProfileService.ApplyAllPermanentUpgrades(loadout)`** in bootstrap. Verify a purchased node's effect actually applies in-game.

8. **Ship XP & level.** Add fields, grant on enemy kill + stage clear, gate one node behind a level requirement, verify state.

9. **Polish:** currency widget on main menu, ship-XP bar, animated stars, sounds, etc.

10. **Migration safety pass:** test that an old player who already had `HighestUnlockedStage` set carries that into the new profile cleanly.

---

## 6. Future-proofing notes

- **Adding a new ship:** create `Ship3Loadout`, build a `Ship3Tree.asset` referencing existing universal effects + new Ship3-specific effect SOs. No changes to `RunUpgradePicker`, `PlayerProfileService`, or `StageFlowManager`.
- **Adding a new upgrade type that doesn't fit any existing effect class:** write one new `UpgradeEffect` subclass (~15 lines), make an `.asset`, drop into a tree. Done.
- **Multi-effect nodes (e.g. "+10 HP and -5% cooldown"):** design choice — add an optional `UpgradeEffect[] extraEffects` array to `UpgradeNode`, OR write a "composite effect" subclass that holds child effects. The composite-effect subclass is cleaner and doesn't change the node schema.
- **Conditional effects** (e.g. "+20% damage when below 50% HP"): subclass `UpgradeEffect`, store a tag on `ShipLoadout` or `PlayerHealth`, mutate behavior conditionally. Architecture supports this natively because each effect has its own `Apply` body.
- **Migration:** because nodes use string `nodeId`s and effects are SO references, renaming or deleting an effect class won't silently break old saves — `PlayerProfileService` just ignores nodeIds it can't resolve and logs a warning.
- **Prestige / reset:** single method `PlayerProfileService.PrestigeReset()` that clears `nodeLevels`/`shipLevels` and grants a prestige token. Trivially addable later.

---

## 7. Decisions to make before coding

These are *content/design* decisions, not architecture. Listed here so you don't forget them:

1. **In-run picks: full catalog or tree-gated?** (Recommendation above: full catalog.)
2. **Currency rates** — base reward per stage, star multipliers, endless drip rate, first-clear bonus, ship-level XP curve. All live in `BalanceConfig.asset`, all tunable without code.
3. **Star thresholds** — per stage, in `StageDefinition`. Time-to-clear and damage-taken are the easiest two to start with; can add more conditions (e.g. "no death", "kill all enemies", "boss clear under X seconds") via a flexible `IStarCondition` interface if needed later.
4. **Ship level cap** — 10? 20? Doesn't matter for code, just for content.
5. **Permanent vs in-run upgrade tuning split** — should permanent upgrades be small (≈3-5%) and in-run picks be big (≈15-25%)? Or vice versa? A design decision; both fit the architecture.
6. **First currency on a fresh save** — give 0 (forces first run before any tree purchase) or seed 100 (lets the tutorial-stage feel rewarding immediately)?

---

## 8. What to read back after a context compact

If we lose context, the entry points are:
- This file (`Docs/Plan_UpgradeRework.md`) — the plan.
- `Scripts/Upgrades/RunUpgradeManager.cs` — the system being replaced.
- `Scripts/Menu/StageFlowManager.cs` — the orchestrator that calls the picker.
- `Scripts/Menu/GameSession.cs` — current persistence (will be split into `PlayerProfile`).
- `Scripts/Player/ShipLoadout.cs` — the polymorphism point all effects pivot through.
