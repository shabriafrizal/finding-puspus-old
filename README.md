# Finding Puspus — Unity Jam Starter Kit + Roguelike

A persistent bootstrap + singleton + C# event architecture, wired into a playable
`MainMenu → Level_01` loop. **Level_01 is now the top-down roguelike charge-shooter arena**,
so pressing Start on the main menu launches the roguelike by default.

Open `Assets/Scenes/MainMenu.unity` and press **Play**, or open
`Assets/Scenes/Level_01.unity` and press **Play** directly (the level promotes itself to
`Playing`).

## Documentation

Full documentation lives in [`Docs/`](Docs/README.md): architecture, system guides
(core, player, combat, enemy AI, upgrades & skills, UI, editor tooling), a complete
[API reference](Docs/09-api-reference.md), the
[project structure map](Docs/10-project-structure.md), and
[extension recipes](Docs/11-extending-the-game.md). The docs are kept in sync with the
code by the [`update-docs`](.opencode/skills/update-docs/SKILL.md) OpenCode skill — see
[AGENTS.md](AGENTS.md).

## Controls (Level_01)

| Input | Action |
| --- | --- |
| `WASD` / arrows | 8-directional movement |
| Mouse | Aim — sprite flips left/right, aim pivot rotates 360° |
| Hold LMB | Charge: Low → Medium (0.5s) → High (1.2s) |
| Release LMB | Fire toward the cursor |
| `1` / `2` / `3` | Use the skill in skill slot 1 / 2 / 3 (rebindable, including mouse buttons / wheel) |
| `Esc` / HUD Pause button | Open the pause menu |
| On-screen buttons | Win stage / open upgrades |

### Pause menu

The in-scene pause menu (`PausePanel`) pauses with `Time.timeScale = 0`, hides the HUD and
offers:

- **Resume** (or `Esc` again)
- **Restart Level**
- **Main Menu**
- Master / Music / SFX sliders and a fullscreen toggle (`OptionsUI` + `OptionsManager`)

`SceneUIManager` toggles the HUD, pause panel and game-over panel from `GameManager` state.
While the stage-upgrade screen is open, `GameManager.PauseInputEnabled` is disabled so `Esc`
cannot open pause on top of the upgrade selection. The game-over panel also offers **Retry** and
**Main Menu**.

Charge tiers:

| Tier | Damage | Bullet speed | Player move speed |
| --- | --- | --- | --- |
| Low | 1.0x | 1.0x | 100% |
| Medium | 1.5x | 1.3x | 70% |
| High | 2.5x | 1.8x | 40% |

Kill all three training dummies (or press **Win Stage**) to open the 3-card upgrade screen.
Picking a card applies the upgrade to `PlayerStats` and resumes play.

## Level_01 scene layout

`Level_01` is organized by responsibility so the Hierarchy reads like the level is built:

```text
Environment                  static level geometry
├── Arena
│   ├── Floor
│   └── Walls                Wall Top / Bottom / Left / Right
└── Lighting
    └── Global Light 2D

Gameplay                     everything that acts during play
├── Player                   RoguelikePlayer prefab instance
├── Targets                  training dummies
└── Systems
    ├── Level Bootstrap      direct-Play support
    └── Stage Controller     watches dummies, opens the upgrade screen

Cameras
└── Main Camera

UI Canvas                    screen-space UI only
├── UI Systems               SceneUIManager / StageUpgradeUI / GameFlowUI
├── HUD
├── PausePanel
├── GameOverPanel
└── UpgradePanel

EventSystem
```

Gameplay managers no longer sit on the Canvas; UI managers are grouped under
`UI Canvas/UI Systems`. If the layout gets messy again, open `Level_01` and run
**Tools > Organize Level Scene**. The operation is executable in edit mode, is a single
Undo step (`Ctrl+Z`), and can be run repeatedly.

## What is implemented

```
Assets/
├── Art/PlaceholderSquare.png        1×1 m white sprite used by the demos
├── Audio/GameMixer.mixer            Master / BGM / SFX groups + exposed volumes
├── Editor/
│   ├── JamStarterKitSetup.cs        Managers, mixer, MainMenu wiring
│   ├── JamDemoSceneBuilder.cs       Legacy platformer scene generator
│   ├── RoguelikeDemoBuilder.cs      Level_01 / roguelike prefabs + upgrades
│   ├── EnemyAISetup.cs              Enemy layers, stats assets + prefab variants
│   ├── AimCameraSetup.cs            Cinemachine follow rig installer (aim camera)
│   ├── LevelSceneOrganizer.cs       Regroups the Level_01 Hierarchy by responsibility
│   └── JamSetupUtils.cs             UI/asset/serialization helpers
├── Prefabs/
│   ├── Enemies/
│   │   ├── EnemyBase.prefab         Shared body + collider + alert canvas
│   │   ├── EnemyMelee.prefab        Melee variant
│   │   ├── EnemyRanged.prefab       Ranged variant + FirePoint
│   │   ├── EnemyTanker.prefab       Tanker variant
│   │   └── EnemyProjectile.prefab   Enemy bullet
│   ├── Player/
│   │   ├── RoguelikePlayer.prefab   Top-down player + aim pivot + fire point
│   │   └── Player.prefab            Legacy platformer demo prefab (unused by Level_01)
│   └── Projectiles/
│       └── Projectile.prefab        Charged bullet
├── Resources/
│   ├── [SYSTEMS].prefab             Persistent managers (must stay in Resources)
│   └── Skills/                      SkillData assets (Skill_Dash, ...)
├── Scenes/
│   ├── MainMenu.unity               Start / Quit wired to GameFlowUI
│   └── Level_01.unity               Roguelike charge-shooter arena (default)
├── ScriptableObjects/
│   ├── Upgrades/                    UpgradeData assets
│   │   ├── Stats/                   MaxHealth, AttackDamage, MoveSpeed, BulletSpeed, BulletSize, CritRate, CritDamage
│   │   └── Active/                  Dash, Bubble Shield, Multi Shot
│   └── Enemies/                     EnemyStats_{Melee,Ranged,Tanker}.asset
├── Scripts/
│   ├── Core/
│   │   ├── GameState.cs             MainMenu / Playing / Paused / GameOver / Victory
│   │   ├── Singleton.cs             Cached singleton with domain-reload recovery
│   │   ├── JamBootstrapper.cs       Spawns Resources/[SYSTEMS] before the first scene
│   │   ├── GameManager.cs           State machine, score, pause, scene flow
│   │   ├── SceneLoader.cs           Async load + unscaled fade
│   │   ├── AudioManager.cs          Looping BGM + pitch-randomized SFX
│   │   └── OptionsManager.cs        PlayerPrefs + AudioMixer dB conversion
│   ├── UI/
│   │   ├── SceneUIManager.cs        Toggles HUD / Pause / GameOver / Victory
│   │   ├── GameFlowUI.cs            Reusable button handlers (start, restart, menu…)
│   │   ├── OptionsUI.cs             Binds sliders/toggle to OptionsManager + skill keybind rows
│   │   ├── PlayerStatsUI.cs         HP text/bar for the roguelike stat block
│   │   ├── StatsDebugUI.cs          Live damage/speed/charge readout
│   │   ├── ChargeBarUI.cs           Charge progress bar with tier colors
│   │   ├── EnemyHealthBarUI.cs      Floating enemy HP bar + idle fade
│   │   ├── FloatingDamageText.cs    One animated damage number
│   │   ├── FloatingDamageTextSystem.cs Spawns default/critical numbers
│   │   ├── StageUpgradeUI.cs        3-card upgrade screen on stage clear
│   │   └── UpgradeCardUI.cs         One clickable upgrade card
│   ├── Player/
│   │   ├── PlayerInputReader.cs     Keyboard + mouse + gamepad (new Input System)
│   │   ├── PlayerStats.cs           Roguelike stats, float HP, applied upgrades
│   │   ├── PlayerTopDownMovement.cs 8-dir movement, mouse facing + aim pivot
│   │   ├── PlayerChargeShooter.cs   3-tier hold-to-charge shooting
│   │   ├── Projectile.cs            Bullet; damage + charge-tier knockback through IDamageable
│   │   ├── AimCameraTarget.cs       Player-anchored look-ahead target for the Cinemachine camera
│   │   ├── PlayerMovement.cs        Legacy platformer movement (unused by Level_01)
│   │   └── PlayerHealth.cs          Legacy platformer health (unused by Level_01)
│   ├── Combat/
│   │   ├── IDamageable.cs           Damage interface for enemies / targets
│   │   └── DamageInfo.cs            Damage amount, Default/Critical mode + optional knockback
│   ├── Enemies/
│   │   ├── EnemyStatsSO.cs          Per-archetype tuning asset (includes roam + knockback)
│   │   ├── EnemyBase.cs             Idle/Standby/Attack FSM, roam, alert, knockback
│   │   ├── EnemyMelee.cs            Chase + single-target hit
│   │   ├── EnemyTanker.cs           Wind-up AoE slam + resistance to knockback
│   │   ├── EnemyRanged.cs           Range + line-of-sight shooter
│   │   ├── EnemyProjectile.cs       Enemy bullet (lifetime, IDamageable hit)
│   │   └── EnemyAlertUI.cs          One-shot world-space "!" over the enemy
│   ├── Upgrades/
│   │   └── UpgradeData.cs           Stat / Passive / Active upgrade asset
│   └── Demo/
│       ├── TrainingDummy.cs         Destructible stage target
│       ├── StageController.cs       Opens upgrades when the last dummy dies
│       ├── DamageOnTouch.cs         Legacy hazard component
│       ├── GoalZone.cs              Legacy victory trigger
│       ├── DemoDebugButtons.cs      Legacy HUD test helpers
│       └── LevelBootstrap.cs        Makes direct-play on a level work
└── Settings/
    ├── Rendering/
    │   ├── UniversalRP.asset        URP pipeline asset (active in Graphics settings)
    │   ├── Renderer2D.asset         2D renderer used by the pipeline
    │   ├── DefaultVolumeProfile.asset
    │   └── UniversalRenderPipelineGlobalSettings.asset
    ├── Input/InputSystem_Actions.inputactions
    └── Scenes/URP2DSceneTemplate.unity
```

> `Assets/ProjectSettings/` is created and owned by the Coffee UIEffect package (its
> preset/settings path is hard-coded), and `Assets/Resources/` must stay at the root
> because `JamBootstrapper` loads `[SYSTEMS]` from it by name.

## Roguelike systems

### Player rig

`RoguelikePlayer.prefab` is laid out as:

```text
RoguelikePlayer (tag: Player)
 ├── Rigidbody2D (body type Dynamic, gravity 0, freeze rotation Z)
 ├── CircleCollider2D
 ├── PlayerInputReader
 ├── PlayerStats
 ├── PlayerTopDownMovement  (Character Sprite / Aim Pivot assigned)
 ├── PlayerChargeShooter    (Fire Point / Projectile Prefab assigned)
 └── AimPivot
      ├── Gun (sprite)
      └── FirePoint
```

`Projectile.prefab` needs a `Rigidbody2D` (gravity 0), a **trigger** `Collider2D`, and the
`Projectile` component. It reads its damage, speed and enemy knockback from the charge tier
at fire time.

### Upgrades

`PlayerStats` holds base values plus one additive bonus pool. The only supported stats are:

- `+15% Max Health` (also heals the gained amount)
- `+10% Attack Damage`
- `+10% Move Speed`
- `+10% Bullet Speed`
- `+15% Bullet Size`
- `+5% Crit Rate` (flat; base crit chance 10%, so two picks give 20%)
- `+20% Crit Damage` (base crit damage 150%, so two picks give 210%)

Every stat stacks **additively on the base value**, never compounding. Crit Rate is a
flat chance bonus, so it is added directly instead of multiplying its base:

```text
final = base * (1 + sum of picked percentages)   // most stats
final = base + sum of picked percentages         // Crit Rate
two +10% picks -> 1.20x, not 1.21x
crit: 10% + 5% + 5% -> 20%
```

The same rule drives skill levels (`SkillMath`): cooldown, duration and effect values are computed
from the base value and `level - 1`, so level 3 never compounds on level 2.

`StageUpgradeUI.OpenUpgradeScreen()` pauses time, picks three random upgrades, shows the cards and
restores the previous time scale. Only the seven stats and three skills above can ever be offered;
older pools are ignored until the installer stamps the new content version. `StageController` opens
the screen automatically for the test dummies.

### Active skills, HUD and keybinds

Three skill slots, bound to `1`, `2`, `3` by default. The HUD shows three 150×150 icons at bottom
center, with the skill name and level/status (`READY`, cooldown, `ACTIVE`) just above each icon and
a cooldown fill over it.

- **New skill**: the upgrade card opens the *Equip Skill* menu. Choose a slot and the skill is
  assigned to that slot/key. A filled slot is replaced and its level is lost.
- **Owned skill**: the card upgrades it one level, up to its `Max Level`. Maxed skills are not offered.
- **Rebinding**: open the pause menu (Options) and click a binding in the **SKILL KEYBINDS**
  column, then press the new key, mouse button or wheel direction (or use the binding button
  in the equip menu). Left click stays reserved for shooting; duplicates swap slots.

| Skill | Cooldown | Duration | Effect | Stacking (additive on base) |
| --- | --- | --- | --- | --- |
| Dash | 10s | 0.15s dash | Dashes in your move direction (toward the cursor if standing still) | +1.5 distance (base 4) |
| Bubble Shield | 20s | 10s | Covers the next single hit | +5s duration (base 10s) |
| Multi Shot | 15s | 5s | Each shot fires 2 bullets in a spread | +1 bullet (base 2) |

Skill assets live in `Assets/Resources/Skills/`. Edit them to rebalance `Max Level`, cooldown,
duration and effect values. Cooldown reduction per level defaults to 0, so the listed cooldowns are
exact; it can be raised in the asset (capped at 75%).

Related code: `SkillDefinition` (spec values), `SkillData` (asset), `SkillLibrary` (asset/default
resolution), `SkillSlotController` (slots, bindings, cooldowns, effects), `SkillBinding` (key /
mouse button / wheel binding), `SkillBarUI` (HUD), `SkillSlotPickerUI` (equip/keybind menu),
`PlayerStats.ShieldCharges` / `MultiShotCount`.

> The HUD, menu, slots and default assets are also created at runtime if the editor installer was
> never run, so pressing Play on `Level_01` always works.

### Damage

Any enemy/target can implement `IDamageable`. Enemies that also implement `IDamageableWithInfo`
receive the damage amount and `DamageMode` together, which is how critical hits are passed through:

```csharp
public class MyEnemy : MonoBehaviour, IDamageable, IDamageableWithInfo
{
    public bool IsAlive => health > 0f;
    public void TakeDamage(float amount) => TakeDamage(new DamageInfo(amount));
    public void TakeDamage(DamageInfo damage) { /* subtract, die, show text, etc. */ }
}
```

`Projectile` applies damage to the first `IDamageable` it hits, ignores the player and other
projectiles, and destroys itself. If the target supports `IDamageableWithInfo`, the projectile
forwards the crit flag rolled by `PlayerChargeShooter`.

### Floating damage text

`FloatingDamageTextSystem` spawns animated numbers above enemies; `TrainingDummy` calls it from
`TakeDamage`. The system creates a world-space canvas on demand, so no scene wiring is required.

- **Default** mode: warm-white, smaller font, quick rise and fade.
- **Critical** mode: gold bold text, much larger font, stronger overshoot pop, shake and rotation.

The styles are serialized, so add a `FloatingDamageTextSystem` component to a scene object if you
want to tune sizes, colours, lifetimes or animation curves. Other enemies can call:

```csharp
FloatingDamageTextSystem.Spawn(worldPosition, amount, DamageMode.Critical);
```

### Enemy health bars

`TrainingDummy` raises `Damaged(dummy, currentHealth, maxHealth)` on every hit, and every
`EnemyBase` archetype (Melee, Ranged, Tanker and custom subclasses) raises
`HealthChanged(enemy, currentHealth, maxHealth)`. `EnemyHealthBarUI` binds to either event and
shows a small world-space bar above the enemy:

- The bar starts **hidden** and appears on the enemy's first hit.
- Damage snaps the bar to **100% opacity** and restarts its inactivity timer.
- After **3 seconds** with no damage, the opacity is lerped to 0% over **0.5 seconds**.
- Any later hit immediately restores full opacity and restarts the timer.
- `ApplyDamage(current, max)` / `NotifyDamaged()` let a custom `IDamageable` drive the same bar.

Both `TrainingDummy.Awake` and `EnemyBase.Awake` create a bar automatically when
`showHealthBar` is enabled and no bar is already attached, so existing scenes and prefab
variants keep working (a hand-placed bar always wins). New levels get serialized bars from the
builder. Use **Tools > Roguelike Kit > Add Enemy Health Bars** to add bars to every bar-less
dummy or enemy in an existing open scene.

## Using the core systems

```csharp
// State / score
GameManager.Instance.StartNewGame("Level_01");
GameManager.Instance.AddScore(10);
GameManager.Instance.TriggerVictory();
GameManager.Instance.SetState(GameState.Paused);

// Scene flow
SceneLoader.Instance.LoadScene("Level_02");
SceneLoader.Instance.ReloadCurrentScene();

// Audio (uses the generated mixer automatically)
AudioManager.Instance.PlayBGM(musicClip);
AudioManager.Instance.PlaySFX(hitClip);

// Options (0..1 sliders, stored in PlayerPrefs)
OptionsManager.Instance.SetMasterVolume(0.7f);

// Roguelike upgrades
PlayerStats stats = FindAnyObjectByType<PlayerStats>();
stats.ApplyUpgrade(upgradeData);
```

Subscribe to events from scene scripts and always unsubscribe in `OnDisable`:

```csharp
private void OnEnable()  => GameManager.OnStateChanged += HandleState;
private void OnDisable() => GameManager.OnStateChanged -= HandleState;
```

## Event flow

```
Projectile → IDamageable.TakeDamage
PlayerStats.OnPlayerDied ──► GameManager.TriggerGameOver()
                                  │
GameManager.SetState(state) ──────┼──► GameManager.OnStateChanged
                                  │        ├── SceneUIManager toggles panels
                                  │        └── your gameplay systems react
                                  └──► Time.timeScale = 0 while Paused
```

`SceneLoader` resets `Time.timeScale` before loading so a paused game cannot stay frozen.

## Editor setup / regeneration

Roguelike level:

- `Tools > Roguelike Kit > Open Level 01`
- `Tools > Roguelike Kit > Build Level 01 (Roguelike)` creates missing prefabs, upgrade assets,
  and the Level_01 scene. It only builds the scene when Level_01 is missing; delete the scene
  first if you want a clean regeneration.
- `Tools > Organize Level Scene` regroups the open Level_01 Hierarchy by responsibility
  (Environment / Gameplay / Cameras / UI Canvas / EventSystem).
- `Tools > Roguelike Kit > Add Enemy Health Bars` adds a world-space bar to every
  `TrainingDummy` or `EnemyBase` in the open scene that does not already have one.
- `Tools > Roguelike Kit > Install Skill System` creates the seven stat upgrades, the three skill
  upgrades and the SkillData assets in `Resources/Skills`, deletes the removed stats, adds
  `SkillSlotController` to the player prefab, and stamps the upgrade pool in Level_01. It never
  overwrites values you already tuned, and the game runs without it.
- `Tools > Roguelike Kit > Install Aim Camera` adds the Cinemachine follow rig (brain, camera and
  cursor look-ahead target) to the open scene. Re-running preserves tuned values; save the scene
  afterwards to keep the rig.

Jam kit:

- `Tools > Jam Starter Kit > Setup Project` creates missing managers/mixer/MainMenu wiring.
- `Tools > Jam Starter Kit > Wire Main Menu Buttons` re-wires Start/Quit if needed.

## Notes

- The project uses the **new Input System** (`Project Settings > Player > Active Input Handling`).
  `GameManager` reads Escape and `PlayerInputReader` reads keyboard/mouse/gamepad directly, so the
  kit works before any Input Actions are configured. `[DefaultExecutionOrder(-100)]` guarantees
  input is read before movement/shooting.
- Enter Play Mode Options is enabled without Domain Reload. The singleton accessor recovers a live
  manager if static state is cleared, and managers reset static events on `SubsystemRegistration`.
- `Level_01` is the roguelike arena. The old platformer `Player.prefab`, `PlayerMovement` and
  `PlayerHealth` remain as examples but are no longer used by the default level.
- Placeholder art is intentionally simple: replace `Assets/Art/PlaceholderSquare.png` and the
  arena geometry once the core toy is fun.

## Verification

The roguelike arena was built as a standalone Windows player and exercised automatically:
base stats, Low/Medium/High move-speed penalties, projectile damage/speed for all three tiers,
dummy damage/death, stage-clear UI with three cards, time-scale pause/resume, upgrade application,
and the Max Health instant heal. Result: **0 failures**.

The pause flow was also tested end-to-end: HUD pause button, pause state + time scale, audio
slider application, resume, restart, Main Menu, game-over panel + Retry, and the upgrade-screen
pause lock. Result: **0 failures**.

A scene-load race found by the pause test was fixed: if a load is requested during an active
fade/load, `SceneLoader` now queues the latest scene instead of dropping it.
