# 11 — Extending the Game

Recipes for the most common additions, following the codebase's existing conventions.

## Conventions checklist

Whatever you add, follow these rules and the systems will cooperate:

- **Events over references** — expose C# events; subscribe in `OnEnable`, unsubscribe in
  `OnDisable`. Never hold cross-scene object references.
- **Respect time scale** — gameplay logic in `Update`/`FixedUpdate` should early-out on
  `Time.timeScale == 0f` (and on `stats.IsDead` for player-driven logic).
- **Additive math only** — new bonuses go through `StatBlock`/`SkillMath`; never multiply
  a previously upgraded value.
- **Self-heal at runtime** — find dependencies with `FindAnyObjectByType` when the
  serialized field is empty. UI is authored in prefabs and binds its children by name (see
  `SkillBarUI`, `SkillSlotPickerUI`), but still builds itself at runtime when that
  hierarchy is missing. Scene-authored HUD like `SkillBarUI` binds to its tiles.
- **No namespaces, no asmdefs** — match the existing style.
- **Reset statics** — if you add a class with static events or a static cache, clear them
  in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method.

## Add a new enemy

1. Create a `MonoBehaviour` implementing `IDamageable`; add `IDamageableWithInfo` to
   receive crit flags:

   ```csharp
   [RequireComponent(typeof(Collider2D))]
   public class Slime : MonoBehaviour, IDamageable, IDamageableWithInfo
   {
       [SerializeField] private float maxHealth = 40f;
       public float CurrentHealth { get; private set; }
       public bool IsAlive => CurrentHealth > 0f;

       private void Awake() => CurrentHealth = maxHealth;

       public void TakeDamage(float amount) => TakeDamage(new DamageInfo(amount));

       public void TakeDamage(DamageInfo damage)
       {
           if (damage.Amount <= 0f || !IsAlive) return;
           CurrentHealth = Mathf.Max(0f, CurrentHealth - damage.Amount);
           FloatingDamageTextSystem.Spawn(transform.position, damage);
           if (!IsAlive) Destroy(gameObject, 0.2f);
       }
   }
   ```

2. Give it a collider (projectiles need something to hit; their own collider is a
   trigger, so either works).
3. Health bar: subclassing `EnemyBase` gives you one automatically (it binds to
   `HealthChanged` / `Died`). For a plain `IDamageable`, either raise
   `Damaged(enemy, current, max)` / `Killed(enemy)` events shaped like `TrainingDummy`'s
   or drive a bar manually with `EnemyHealthBarUI.ApplyDamage(current, max)`.
4. To make kills advance the stage, hook your wave manager into
   `StageUpgradeUI.OpenUpgradeScreen()` the way `StageController` does.
5. Add `IProjectileBlocker` to the class declaration if player shots should stop on it
   instead of piercing through (the `EnemyTanker` does this).

## Add an enemy archetype

The `Assets/Scripts/Enemies` kit already provides the FSM, alert propagation and damage
plumbing. For a new archetype (for example a charger):

1. Create an `EnemyStatsSO` (**Create > Roguelike > Enemy Stats**) with the new tuning.
2. Subclass `EnemyBase` directly, or `EnemyMelee` to reuse the chase/range loop, and
   implement `PerformAttack()`:

   ```csharp
   public class EnemyCharger : EnemyBase
   {
       [SerializeField] private float dashSpeed = 8f;

       protected override void UpdateAttack()
       {
           // Custom approach logic before the default chase/range check.
           base.UpdateAttack();
       }

       protected override void PerformAttack()
       {
           if (TargetDamageable == null || !TargetDamageable.IsAlive) return;
           TargetDamageable.TakeDamage(Stats.AttackDamage);
       }
   }
   ```

   Override `UpdateIdle()` only if you need a different awareness loop, and
   `UpdateStandby()` for a different alert reaction. Do **not** re-enter
   `Standby`/`EnterStandby()` from `UpdateAttack()` — that is what would replay the "!".
   `Attack` already covers both chasing and striking.

3. Duplicate a prefab variant, replace/add the concrete component and assign the new stat
   asset. Set `Enemy Layer Mask` to `Enemy` and `Obstacle Layer Mask` to `Obstacle`.
4. Keep `PerformAttack()` short and non-blocking; use a coroutine (like
   `EnemyTanker`) for wind-ups, and call `StopMoving()`/`FaceDirection()` as needed.
5. Add the archetype to the layer/prefab checklist in
   [12 — Enemy AI](12-enemy-ai.md).

## Add or rebalance a stat upgrade

1. The stat must exist in `StatType` — adding an eighth stat means: extend the enum,
   add a base value + getter to `PlayerStats`, and add a `StatUpgradeDefinition` entry.
2. Rebalancing an existing card: edit `StatUpgradeDefinition.All` (name, description,
   bonus) — the runtime pool and the next **Install Skill System** run both pick it up.
3. Bump `UpgradeLibrary.ContentVersion` (and `SkillLibrary.ContentVersion` when skills
   changed) so stamped scenes are regenerated from the new defaults.

## Add a new skill

1. Add a value to `SkillType` and its spec to `SkillDefinition.Get` (name, description,
   max level, cooldown, duration, base value, per-level growth).
2. Handle activation in `SkillSlotController.TryActivate` (and cleanup in `EndEffect`
   when the skill has a timed effect).
3. Extend `StageUpgradeUI.GetCardDescription` with the per-level text for the card.
4. Run **Tools > Roguelike Kit > Install Skill System** to author the assets, or let the
   runtime fallbacks create them.

## Add a level

1. Copy Level_00 or Level_01, or build a scene with: a camera, a `LevelBootstrap`, a
   player prefab instance, targets, a `StageController` object, a `GoalZone` object, and a
   UI canvas with `SceneUIManager` (+ `GameFlowUI` for buttons).
2. Add it to **File > Build Settings**.
3. Point the previous level's `GoalZone.nextSceneName` at it (leave the last level empty
   to finish the run at `Victory`).
4. `StageController` finds the targets and the `GoalZone` automatically; the exit stays
   locked until the reward card is picked.
5. Scene names are strings — if you rename `MainMenu`/`Level_00`/`Level_01`, update the
   builder constants in `JamStarterKitSetup` and `RoguelikeDemoBuilder`, plus the
   serialized `firstLevelSceneName` / `nextSceneName` fields.

## Add a UI panel

1. Add the panel under `UI Canvas` and register it in `SceneUIManager`'s serialized
   fields if it is state-driven.
2. Put the *controller* on `UI Canvas/UI Systems` so it stays active while its panel is
   hidden.
3. Modal screens: copy the `StageUpgradeUI` pattern — store `previousTimeScale`, set
   `Time.timeScale = 0`, `GameManager.SetPauseInputEnabled(false)` on open, restore both
   on close (including from `OnDisable`).

## Rebalance skills

Edit the assets in `Assets/Resources/Skills/` (created by Install Skill System) — or the
defaults in `SkillDefinition` when assets don't exist. Cooldown reduction per level is
capped at 75%; durations scale up to +100% per level.

## Replace the placeholder art

- `Assets/Art/PlaceholderSquare.png` is the only art the systems depend on; the player
  (`Assets/Art/Sprite/Player`, wired into `PlayerVisualState` clips) and the enemy archetypes
  (`EnemySpriteAnimator`) already use real sprites, and the projectile/arena can still be
  swapped on their prefabs.
- The Coffee UIEffect package is available for UI polish — its settings live in
  `Assets/ProjectSettings/` (do not move that folder).

## Regenerate from scratch

1. Delete `Assets/Scenes/Level_01.unity` (the builder only creates it when missing).
2. **Tools > Roguelike Kit > Build Level 01 (Roguelike)**
3. **Tools > Roguelike Kit > Install Skill System**
4. **Tools > Organize Level Scene** (optional tidy-up; works on Level_00 too)
