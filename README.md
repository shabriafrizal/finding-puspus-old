# Finding Puspus — Unity Jam Starter Kit + Roguelike

A persistent bootstrap + singleton + C# event architecture, wired into a playable
`MainMenu → Level_00 → Level_01` loop, plus a self-contained final-boss arena in
**Level_10**. **Level_00 is the tutorial** (training dummies) and **Level_01 is the first
combat arena** (three easy enemies). Both levels use the same loop: clear the targets, pick
a reward card, then walk into the exit trigger. `Level_10` instead spawns `THE WARDEN`, plays
a title-card cutscene, and ends on a victory summary with a Main Menu button.

Open `Assets/Scenes/MainMenu.unity` and press **Play**, or open
`Assets/Scenes/Level_00.unity` / `Level_01.unity` and press **Play** directly (the level
promotes itself to `Playing`).

## Documentation

Full documentation lives in [`Docs/`](Docs/README.md): architecture, system guides
(core, player, combat, enemy AI, upgrades & skills, UI, editor tooling), a complete
[API reference](Docs/09-api-reference.md), the
[project structure map](Docs/10-project-structure.md), and
[extension recipes](Docs/11-extending-the-game.md). The docs are kept in sync with the
code by the [`update-docs`](.opencode/skills/update-docs/SKILL.md) OpenCode skill — see
[AGENTS.md](AGENTS.md).

## Controls (both levels)

| Input | Action |
| --- | --- |
| `WASD` / arrows | 8-directional movement |
| Mouse | Aim — sprite flips left/right, aim pivot rotates 360° |
| Hold LMB | Charge: Low → Medium (0.5s) → High (1.2s) |
| Release LMB | Fire toward the cursor |
| `1` / `2` / `3` | Use the skill in skill slot 1 / 2 / 3 (rebindable, including mouse buttons / wheel) |
| `Esc` / HUD Pause button | Open the pause menu |
| On-screen buttons | Win stage / open upgrades |

**Ammo:** one shot per magazine, then a **2 s automatic reload**. You can move during the
reload, but attack input is ignored until it finishes. High-tier shots pierce up to 3
enemies, but the Tanker blocks the bullet.

**Quills:** the player is a hedgehog — every shot throws one of her quills and costs no HP
by default. Raising `quillHealthCost` on `PlayerChargeShooter` makes each shot spend that
much HP (once per shot, Multi Shot included), and firing is refused when HP is at or below
the cost.

**Animation:** `Dog` (melee), `Rabbit` (ranged), `Beetle` (tanker) and the Turtle pirate boss
play sprite flipbooks — idle, walk and a one-shot attack — through `EnemySpriteAnimator`,
driven by `EnemyBase.SetVisualState`. The player plays idle, walk, charge, attack and reload
clips through `PlayerVisualState`. The base `EnemyBase`
prefab still uses the color tint placeholder.

### Pause menu

The in-scene pause menu (`PausePanel`) pauses with `Time.timeScale = 0`, hides the HUD and
offers:

- **Resume** (or `Esc` again)
- **Options** - master / music / SFX sliders and mute toggles, a fullscreen toggle and the
  **SKILL KEYBINDS** column, all authored in `Assets/Prefabs/UI/PausePanel.prefab`
- **Restart Run** — opens a confirmation dialog, then starts a fresh run from **Level_00**
  (run progress, upgrades and skills are reset)
- **Main Menu**

`OptionsUI` and the restart confirmation live in the `PausePanel` prefab; `PauseMenuUI`
closes both sub-screens whenever the pause menu reopens. `SceneUIManager` toggles the HUD,
pause panel and game-over panel from `GameManager` state.
While the stage-upgrade screen is open, `GameManager.PauseInputEnabled` is disabled so `Esc`
cannot open pause on top of the upgrade selection. The game-over panel also offers **Retry** and
**Main Menu**.

Charge tiers:

| Tier | Damage | Bullet speed | Player move speed |
| --- | --- | --- | --- |
| Low | 1.0x | 1.0x | 100% |
| Medium | 1.5x | 1.3x | 70% |
| High | 2.5x | 1.8x | 40% |

Kill all three training dummies in **Level_00** (or press **Win Stage**) to open the 3-card
upgrade screen. Picking a card applies the upgrade to `PlayerStats`, resumes play and unlocks
the green **GoalZone** at the right end of the arena — walk into it to load `Level_01`.
`Level_01` repeats the loop with three `EnemyMelee`, and the numbered arenas chain onward
(`Level_01 → Level_02 → Level_03`). `Level_03`'s exit loads `Level_10`, the final-boss arena
described below.

**Picks carry over.** Stat bonuses and the skill loadout (skill, level and keybinds) are
stored in `RunState`, so the next level starts with the same build. The `GoalZone` also
carries the current health into the next level (clamped to the new max); shield charges and
skill timers still start fresh. **Start** on the main menu clears the run state.

## Level scene layout

`Level_00` and `Level_01` share the same root layout:

```text
Main Camera
Global Light 2D
Floor
Wall Top / Wall Bottom / Wall Left / Wall Right
RoguelikePlayer                 prefab instance
TrainingDummy A/B/C             Level_00 only
EnemyMelee ×3                   Level_01 only
Canvas                          screen-space UI; SceneUIManager / StageUpgradeUI / GameFlowUI live here
├── HUD
├── PausePanel
├── GameOverPanel
└── UpgradePanel
EventSystem
StageController                 clear check → reward → unlock exit
LevelBootstrap                  direct-Play support
GoalZone                        exit trigger (inactive until the reward is picked)
Aim Camera Target
CM Aim Camera
```

Each gameplay script has its own object; UI scripts stay on the Canvas. If you want the
nested `Environment / Gameplay / Cameras / UI Canvas` grouping, run
**Tools > Organize Level Scene** on the open level. The operation is executable in edit
mode, is a single Undo step (`Ctrl+Z`), and can be run repeatedly.

`Level_10` uses the same layout minus the enemies: `BossEncounter` is created at runtime and
instances its cutscene/HUD/victory prefabs from `Resources/Boss/` on the Canvas.

## What is implemented

```
Assets/
├── Art/PlaceholderSquare.png        1×1 m white sprite used by the demos
├── Audio/GameMixer.mixer            Master / BGM / SFX groups + exposed volumes
├── Audio/AudioLibrary.asset         Named SFX/music catalogue (33 template entries)
├── Editor/
│   ├── JamStarterKitSetup.cs        Managers, mixer, audio library, MainMenu wiring
│   ├── JamDemoSceneBuilder.cs       Legacy platformer scene generator
│   ├── RoguelikeDemoBuilder.cs      Level_01 / roguelike prefabs + upgrades
│   ├── EnemyAISetup.cs              Enemy layers, stats assets + prefab variants
│   ├── AimCameraSetup.cs            Cinemachine follow rig installer (aim camera)
│   ├── LevelSceneOrganizer.cs       Regroups a Level_* Hierarchy by responsibility
│   ├── LevelUIPrefabSetup.cs        Extracts the four UI panels into prefabs
│   ├── AudioLibraryFolderImporter.cs  Assigns audio clips from a folder to library entries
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
│   │   └── Player.prefab            Legacy platformer demo prefab (unused by the levels)
│   ├── Projectiles/
│   │   └── Projectile.prefab        Charged bullet
│   ├── Targets/
│   │   └── TrainingDummy.prefab     Reusable dummy (sprite + BoxCollider2D)
│   └── UI/                          HUD / Pause / GameOver / Upgrade panel prefabs
├── Resources/
│   ├── [SYSTEMS].prefab             Persistent managers (must stay in Resources)
│   ├── Boss/BossMinionCatalog.asset Prefab list the final boss summons from
│   ├── Boss/BossVisual.prefab       Turtle pirate flipbook used by the final boss
│   ├── Boss/BossIntro.prefab        Title-card cutscene overlay (editable prefab)
│   ├── Boss/BossHealthBar.prefab    Boss HUD health bar (editable prefab)
│   ├── Boss/BossVictory.prefab      Victory summary screen (editable prefab)
│   ├── Skills/                      SkillData assets (Skill_Dash, ...)
│   └── Upgrades/                    UpgradeData card assets (Stats/ + Active/)
├── Scenes/
│   ├── MainMenu.unity               Start / Quit wired to GameFlowUI
│   ├── Level_00.unity               Tutorial arena (training dummies)
│   ├── Level_01.unity               Combat arena (3 EnemyMelee)
│   └── Level_10.unity               Final-boss arena (runtime BossEncounter + cutscene)
├── ScriptableObjects/
│   └── Enemies/                     EnemyStats_{Melee,Ranged,Tanker}.asset
├── Scripts/
│   ├── Core/
│   │   ├── GameState.cs             MainMenu / Playing / Paused / GameOver / Victory
│   │   ├── Singleton.cs             Cached singleton with domain-reload recovery
│   │   ├── JamBootstrapper.cs       Spawns Resources/[SYSTEMS] before the first scene
│   │   ├── GameManager.cs           State machine, score, pause, scene flow
│   │   ├── RunState.cs              Run-wide stat bonuses + skill loadout (survives level loads)
│   │   ├── SceneLoader.cs           Async load + unscaled fade
│   │   ├── AudioManager.cs          Library-driven SFX pool + crossfading music
│   │   ├── AudioLibrarySO.cs        Named sound entries with O(1) runtime lookup
│   │   ├── AudioNames.cs            Compile-time sound name constants
│   │   ├── OptionsManager.cs        PlayerPrefs volumes/mutes + AudioMixer dB conversion
│   │   └── SpriteYSorter.cs         Y-based sprite depth order for characters
│   ├── UI/
│   │   ├── SceneUIManager.cs        Toggles HUD / Pause / GameOver / Victory
│   │   ├── GameFlowUI.cs            Reusable button handlers (start, restart, menu…)
│   │   ├── PauseMenuUI.cs           Pause sub-screens + restart-run confirmation
│   │   ├── OptionsUI.cs             Binds sliders/toggle to OptionsManager + skill keybind rows
│   │   ├── PlayerStatsUI.cs         HP text/bar for the roguelike stat block
│   │   ├── StatsDebugUI.cs          Live damage/speed/charge readout
│   │   ├── ChargeBarUI.cs           Charge progress bar with tier colors
│   │   ├── ReloadBarUI.cs           Reload progress bar shown while refilling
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
│   │   ├── Projectile.cs            Bullet; damage + charge-tier knockback + pierce
│   │   ├── PlayerVisualState.cs     Sprite flipbook + hit feedback (idle/walk/charge/attack/reload)
│   │   ├── AimCameraTarget.cs       Player-anchored look-ahead target for the Cinemachine camera
│   │   ├── PlayerMovement.cs        Legacy platformer movement (unused by the levels)
│   │   └── PlayerHealth.cs          Legacy platformer health (unused by the levels)
│   ├── Combat/
│   │   ├── IDamageable.cs           Damage interface for enemies / targets
│   │   ├── DamageInfo.cs            Damage amount, Default/Critical mode + optional knockback
│   │   ├── HitParticles.cs          Pooled combat/heal particles (sparks, smoke, dust, heal glints)
│   │   ├── HealthPickup.cs          Absorbed kill-reward ring that heals the player
│   │   └── KillEvents.cs            Global kill broadcast with death position
│   ├── Enemies/
│   │   ├── EnemyStatsSO.cs          Per-archetype tuning asset (includes roam + knockback)
│   │   ├── EnemyBase.cs             Idle/Standby/Attack FSM, roam, alert, knockback
│   │   ├── EnemySpriteAnimator.cs   Sprite flipbook per visual state (Dog/Rabbit/Beetle)
│   │   ├── EnemyMelee.cs            Chase + single-target hit
│   │   ├── EnemyTanker.cs           Wind-up AoE slam + blocks piercing shots
│   │   ├── EnemyRanged.cs           Range + line-of-sight shooter
│   │   ├── BossEnemy.cs             Final boss: strafing ranged AI, minion summons
│   │   ├── BossMinionCatalog.cs     Prefab list loaded from Resources/Boss
│   │   ├── EnemyShots.cs            Runtime enemy bullet builder (no prefab)
│   │   ├── EnemyProjectile.cs       Enemy bullet (lifetime, IDamageable hit)
│   │   └── EnemyAlertUI.cs          One-shot world-space "!" over the enemy
│   ├── Upgrades/
│   │   └── UpgradeData.cs           Stat / Passive / Active upgrade asset
│   └── Demo/
│       ├── TrainingDummy.cs         Destructible tutorial target
│       ├── StageController.cs       Clear check → reward screen → unlock exit
│       ├── BossEncounter.cs         Level_10 boss spawn, cutscene + victory summary
│       ├── DamageOnTouch.cs         Legacy hazard component
│       ├── GoalZone.cs              Level exit trigger (next scene / victory)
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
the screen automatically when the last target dies, then unlocks the level's `GoalZone`.

### Active skills, HUD and keybinds

Three skill slots, bound to `1`, `2`, `3` by default. The HUD shows three cards: a dark frame
with the skill name on a top tab, the icon (or initial letter) and `Level n` on a beige panel, and
the keybind on a small badge under the card. Empty slots show a dark crossed-out card; a vertical
shade drains over the panel during cooldown, and active skills tint the panel (`ACTIVE x.xs`).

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

> The skill menu is authored as `Assets/Prefabs/UI/SkillSlotPicker.prefab` but builds itself at
> runtime when a scene has no instance; slots and default assets fall back the same way, so
> pressing Play on a level scene always works.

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

### Final boss (`Level_10`)

Opening `Level_10` auto-creates `BossEncounter` (a `RuntimeInitializeOnLoadMethod` hook), so
the scene needs no extra objects:

- It spawns `THE WARDEN` - a 160 HP `BossEnemy` with a runtime `EnemyStatsSO` and the Turtle
  pirate flipbook from `Resources/Boss/BossVisual.prefab`. The boss only shoots: it keeps a mid
  distance, steadily orbits, backs off when crowded, fires ~2 projectiles/second (6 damage
  each) and takes a 1.4 s idle breather every 4.5 s. During each breather it summons 1-2
  random **prefab** minions (the shipped `EnemyMelee`, `EnemyRanged` or `EnemyTanker`, up to
  4 alive) through `Resources/Boss/BossMinionCatalog.asset`.
- The intro pans the Cinemachine camera in for a close-up of the boss under a letterboxed
  title card (`Resources/Boss/BossIntro.prefab`). Player controls are locked during the card,
  then the camera pulls back and the boss stays idle for another beat before the fight begins.
- Its idle / walk / attack clips come from the Turtle pirate art: it idles during the breather,
  walks while orbiting and plays the 8-frame attack clip when it fires.
- A huge boss health bar (`Resources/Boss/BossHealthBar.prefab`) is pinned to the top of the
  HUD for this level only, with the name and `current / max` HP.
- Killing it freezes time, triggers `Victory`, and shows the **VICTORY** summary
  (`Resources/Boss/BossVictory.prefab`): max health, damage, speed, bullet and crit stats, the
  three skill slots with levels and keybinds, plus score and elapsed time. **MAIN MENU** loads
  `MainMenu`. Edit those three prefabs in Prefab Mode to change the boss screens.

`StageController` runs with `RewardOnClear = false` on this level, so the boss clear never
opens the upgrade draft.

## Using the core systems

```csharp
// State / score
GameManager.Instance.StartNewGame("Level_00");
GameManager.Instance.AddScore(10);
GameManager.Instance.TriggerVictory();
GameManager.Instance.SetState(GameState.Paused);

// Scene flow
GameManager.Instance.LoadLevel("Level_01");   // keeps Playing
SceneLoader.Instance.LoadScene("Level_02");
SceneLoader.Instance.ReloadCurrentScene();

// Audio (names resolve from Assets/Audio/AudioLibrary.asset)
AudioManager.Instance.PlaySFX(AudioNames.Player_Hit);
AudioManager.Instance.PlayMusic(AudioNames.Music_Lobby);
AudioManager.Instance.StopMusic();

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
- `Tools > Organize Level Scene` regroups the open `Level_*` Hierarchy by responsibility
  (Environment / Gameplay / Cameras / UI Canvas / EventSystem).
- `Tools > Roguelike Kit > Extract UI Prefabs` creates `Assets/Prefabs/UI/`
  (`HUD`, `PausePanel`, `GameOverPanel`, `UpgradePanel`) and replaces those four Canvas
  children in both levels with prefab instances. Edit a prefab once and every level updates.
  Existing prefabs are reused; re-running is safe.
- `Tools > Roguelike Kit > Create Skill Card Prefab` turns the HUD skill cards into
  `Assets/Prefabs/UI/SkillCard.prefab` (three instances under `SkillBar`). Restyle the prefab
  once and every card follows.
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
- `Level_00` is the tutorial and `Level_01` is the first combat arena. Clearing a level opens
  the reward draft; picking a card unlocks the exit `GoalZone`, which loads the next scene
  (or ends the run when `nextSceneName` is empty). The old platformer `Player.prefab`,
  `PlayerMovement` and `PlayerHealth` remain as examples but are no longer used by the levels.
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
