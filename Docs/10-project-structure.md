# 10 — Project Structure

## Directory map

```text
finding-puspus/
├── Assets/
│   ├── Art/                         PlaceholderSquare.png + UI sprites (incl. CardRounded 9-slice) + Sprite/Enemy and Sprite/Player flipbooks
│   ├── Audio/                       GameMixer.mixer (Master / BGM / SFX + exposed volumes) + AudioLibrary.asset (33 named entries)
│   ├── Font/                        MochiyPopPOne-Regular TMP font asset (project default)
│   ├── Editor/                      Editor-only tooling (Assembly-CSharp-Editor)
│   │   ├── JamStarterKitSetup.cs      Setup Project menu + JamAutoSetup ([InitializeOnLoad])
│   │   ├── JamDemoSceneBuilder.cs     Legacy platformer scene generator
│   │   ├── RoguelikeDemoBuilder.cs    Level_01 / roguelike prefab & upgrade builder
│   │   ├── SkillSystemSetup.cs        Install Skill System menu
│   │   ├── EnemyAISetup.cs            Install Enemy AI + level layer setup
│   │   ├── AimCameraSetup.cs          Install Aim Camera (Cinemachine follow rig)
│   │   ├── LevelSceneOrganizer.cs     Organize Level Scene menu
│   │   ├── LevelUIPrefabSetup.cs     Extract UI Prefabs menu (HUD/Pause/GameOver/Upgrade)
│   │   ├── SkillSlotPickerPrefabSetup.cs  Create Skill Slot Picker Prefab menu
│   │   ├── SkillCardPrefabSetup.cs    Create Skill Card Prefab menu (HUD card)
│   │   ├── AudioLibraryFolderImporter.cs  Import Audio From Folder menu
│   │   └── JamSetupUtils.cs           Shared folder/scene/UI/serialization helpers
│   ├── Prefabs/
│   │   ├── Enemies/                   EnemyBase + Melee/Ranged/Tanker + EnemyProjectile
│   │   ├── Player/RoguelikePlayer.prefab   Active top-down rig (Player layer)
│   │   ├── Projectiles/Projectile.prefab   Charged bullet
│   │   ├── Targets/TrainingDummy.prefab    Reusable dummy (sprite + BoxCollider2D)
│   │   └── UI/                             HUD / Pause / GameOver / Upgrade / SkillSlotPicker / SkillCard prefabs
│   ├── ProjectSettings/             Owned by the Coffee UIEffect package (hard-coded path)
│   ├── Resources/
│   │   ├── [SYSTEMS].prefab         Persistent managers — MUST stay in Resources
│   │   ├── Boss/                    BossMinionCatalog.asset · BossVisual · BossIntro · BossHealthBar · BossVictory prefabs · BossProjectile.png
│   │   ├── Particles/               particle_heal.png (heal pickup + `HealSparkles`) · particle_smoke.png (`SmokeBurst`) · particle_soul.png (`SoulEscape`)
│   │   ├── UI/                      StatDamage.png (fallback upgrade icon) · ShieldBubble.png (Bubble Shield visual) · Skills/ skill & stat icons (loaded by `SkillLibrary`)
│   │   ├── Skills/                  SkillData assets — loaded by `SkillLibrary` via `Resources.LoadAll("Skills")`
│   │   └── Upgrades/                UpgradeData card assets — loaded by `UpgradeLibrary` via `Resources.LoadAll("Upgrades")`
│   ├── Scenes/
│   │   ├── MainMenu.unity           Build index 0
│   │   ├── Level_00.unity           Build index 1 — tutorial arena (training dummies)
│   │   └── Level_01.unity           Build index 2 — roguelike arena (enemies)
│   ├── ScriptableObjects/
│   │   └── Enemies/                 EnemyStats_{Melee,Ranged,Tanker}.asset
│   ├── Scripts/                     Runtime code (Assembly-CSharp, global namespace)
│   │   ├── Core/        GameState · Singleton · JamBootstrapper · GameManager · SceneLoader · AudioManager · AudioLibrarySO (+AudioEntry) · AudioNames · OptionsManager · RunState · SpriteYSorter
│   │   ├── Stats/       StatType · StatBlock
│   │   ├── Combat/      IDamageable (+IDamageableWithInfo, IProjectileBlocker) · DamageInfo (+DamageMode) · HitParticles · KillEvents · HealthPickup
│   │   ├── Enemies/     EnemyState · EnemyStatsSO · EnemyBase · EnemySpriteAnimator · EnemyMelee · EnemyTanker · EnemyRanged · BossEnemy · BossMinionCatalog · EnemyShots · EnemyProjectile · EnemyAlertUI
│   │   ├── Player/      PlayerInputReader · PlayerStats · PlayerTopDownMovement · PlayerChargeShooter (+ChargeTier) · Projectile · AimCameraTarget · PlayerVisualState · PlayerMovement* · PlayerHealth*
│   │   ├── Skills/      SkillType+SkillDefinition · SkillData · SkillMath · SkillLibrary · SkillSlotController (+SkillSlotState) · SkillBinding
│   │   ├── Upgrades/    UpgradeData (+UpgradeCategory) · StatUpgradeDefinition · UpgradeLibrary
│   │   ├── Demo/        TrainingDummy · StageController · BossEncounter · LevelBootstrap · GoalZone · DamageOnTouch* · DemoDebugButtons*
│   │   └── UI/          SceneUIManager · GameFlowUI · PauseMenuUI · OptionsUI · PlayerStatsUI · PlayerHealthUI* · StatsDebugUI · ChargeBarUI · ReloadBarUI · StageUpgradeUI · UpgradeCardUI · UIButtonJuice · SkillBarUI · SkillSlotPickerUI · SkillUIUtility · FloatingDamageTextSystem · FloatingDamageText (+DamageTextStyle) · EnemyHealthBarUI
│   ├── Settings/
│   │   ├── Rendering/   UniversalRP.asset (active), Renderer2D.asset, DefaultVolumeProfile.asset, URP GlobalSettings
│   │   ├── Input/       InputSystem_Actions.inputactions
│   │   └── Scenes/      URP2DSceneTemplate.unity
│   └── TextMesh Pro/                TMP essentials (fonts, sprites, settings)
├── Docs/                            This documentation
├── Packages/manifest.json           Package dependencies
├── ProjectSettings/                 Unity project settings
└── .opencode/skills/update-docs/    Doc-maintenance skill for AI agents
```

\* = legacy platformer-demo components; compiled and functional, unused by the level scenes.

## Hard-coded paths (do not move)

| Path | Owned by | Why |
| --- | --- | --- |
| `Assets/Resources/[SYSTEMS].prefab` | `JamBootstrapper` | Loaded by name at boot |
| `Assets/Resources/Skills/` | `SkillLibrary` | Scanned via `Resources.LoadAll<SkillData>("Skills")` |
| `Assets/Resources/Upgrades/` | `UpgradeLibrary` | Scanned via `Resources.LoadAll<UpgradeData>("Upgrades")` |
| `Assets/Resources/Boss/BossMinionCatalog.asset` | `BossEnemy` | Loaded via `Resources.Load<BossMinionCatalog>("Boss/BossMinionCatalog")` |
| `Assets/Resources/Boss/BossVisual.prefab` | `BossEncounter` | Loaded via `Resources.Load<GameObject>("Boss/BossVisual")` |
| `Assets/Resources/Boss/BossIntro.prefab`, `BossHealthBar.prefab`, `BossVictory.prefab` | `BossEncounter` | Loaded via `Resources.Load<GameObject>("Boss/BossIntro" / "Boss/BossHealthBar" / "Boss/BossVictory")` |
| `Assets/Resources/Boss/BossProjectile.png` | `EnemyShots` | Loaded via `Resources.Load<Sprite>("Boss/BossProjectile")` |
| `Assets/Resources/Particles/particle_heal.png` | `HitParticles`, `HealthPickup` | Loaded via `Resources.Load<Sprite>("Particles/particle_heal")` |
| `Assets/Resources/Particles/particle_smoke.png` | `HitParticles` | Loaded via `Resources.Load<Sprite>("Particles/particle_smoke")` |
| `Assets/Resources/Particles/particle_soul.png` | `HitParticles` | Loaded via `Resources.Load<Sprite>("Particles/particle_soul")` |
| `Assets/Resources/UI/StatDamage.png` | `UpgradeLibrary` | Loaded via `Resources.Load<Sprite>("UI/StatDamage")` |
| `Assets/Resources/UI/ShieldBubble.png` | `SkillSlotController` | Loaded via `Resources.Load<Sprite>("UI/ShieldBubble")`; the plain square is the fallback when it is missing |
| `Assets/ProjectSettings/` | Coffee UIEffect package | Preset path is hard-coded in the package |
| `Assets/Scenes/MainMenu.unity`, `Level_00.unity`, `Level_01.unity`, `Level_10.unity` | Builders / `GameFlowUI` / `GoalZone` / `BossEncounter` | Scene names are serialized strings (`firstLevelSceneName`, `nextSceneName`, `BossEncounter.BossSceneName`) and builder constants |
| `Assets/Art/PlaceholderSquare.png` | `JamSetupUtils.PlaceholderSpritePath` | Recreated when missing |

## Scenes

| Scene | Build index | Purpose |
| --- | --- | --- |
| `MainMenu` | 0 | Start / Quit via `GameFlowUI` (Start loads `Level_00`) |
| `Level_00` | 1 | Tutorial arena: player + 3 training dummies + full UI. Clearing opens the reward, then the `GoalZone` loads `Level_01` |
| `Level_01` | 2 | Roguelike arena: player + 3 `EnemyMelee` + full UI. Clearing opens the reward, then the exit loads `Level_02` |
| `Level_10` | 5 | Final-boss arena: the same room layout, but `BossEncounter` spawns `THE WARDEN` at runtime, plays the title-card cutscene and shows the victory summary → Main Menu |

`Level_02` and `Level_03` continue the campaign arenas (`Level_02` → `Level_03` → `Level_10`).
All level scenes share the same layout: each gameplay script sits on its own root object
(`StageController`, `LevelBootstrap`, `GoalZone`) and UI scripts stay on the Canvas.
**Tools > Organize Level Scene** optionally groups them into
Environment / Gameplay / Cameras / UI Canvas / EventSystem — see the tree in
[01 — Overview](01-overview.md) and the root README.

## Prefabs

| Prefab | Contents |
| --- | --- |
| `Resources/[SYSTEMS].prefab` | GameManager · SceneLoader (+fade canvas) · AudioManager · OptionsManager — `DontDestroyOnLoad` |
| `Resources/Boss/BossVisual.prefab` | The boss `Visual` child: SpriteRenderer + `EnemySpriteAnimator` with the Turtle idle/walk/attack clips (scale 0.59) |
| `Resources/Boss/BossIntro.prefab` | Full-screen title-card overlay: `CanvasGroup` + shade + letterbox bars + `BossLabel` / `BossName` / `BossTitle` text |
| `Resources/Boss/BossHealthBar.prefab` | Top-centre 1000×64 HUD bar: name label, red `Fill` image and `BossHealthValue` text |
| `Resources/Boss/BossVictory.prefab` | Full-screen victory screen: title/subtitle, stats and skills bodies, score, and a **MAIN MENU** button wired to its own `GameFlowUI` |
| `Resources/Boss/BossProjectile.png` | The boss bullet sprite (right-facing), swapped in by `EnemyShots.Spawn` |
| `Resources/Particles/particle_heal.png` | Heart-shaped heal art (187×138, 140 PPU): the kill-reward pickup sprite and the `HealSparkles` particle texture |
| `Resources/Particles/particle_smoke.png` | White puff cloud (898×840, 140 PPU): the `SmokeBurst` death-smoke texture |
| `Resources/Particles/particle_soul.png` | Boo ghost art copied from `Art/Sprite/Enemy/boo ghost.png` (578×432, 140 PPU): the `SoulEscape` death-ghost texture |
| `Prefabs/Player/RoguelikePlayer.prefab` | Rigidbody2D + CircleCollider2D + input/stats/movement/shooter(/skills) + `Visual` child (SpriteRenderer, `PlayerVisualState` flipbook) + AimPivot(Gun, FirePoint) - `Player` layer |
| `Prefabs/Projectiles/Projectile.prefab` | Rigidbody2D (gravity 0) + trigger Collider2D + `Projectile` |
| `Prefabs/Targets/TrainingDummy.prefab` | SpriteRenderer + `BoxCollider2D` + `TrainingDummy` (health 25, auto health bar) |
| `Prefabs/UI/{HUD,PausePanel,GameOverPanel,UpgradePanel}.prefab` | The four level UI panels; instanced in both levels by **Extract UI Prefabs**. Button-bearing panels carry their own `GameFlowUI` |
| `Prefabs/UI/SkillSlotPicker.prefab` | Equip/keybind modal (`Title`, `Subtitle`, `PendingIcon`, `Slot_1..3` each with a skill `Icon`, `Key_1..3`, `Hint`, `Back`); an inactive instance is nested in `UpgradePanel.prefab` (created by **Create Skill Slot Picker Prefab**, which reuses it and only adds a Canvas instance when a scene has none) |
| `Prefabs/UI/SkillCard.prefab` | HUD active-skill card (frame, header, panel, icon, glyph, level/status, cooldown shade, keybadge, empty cross); instanced three times under `HUD`'s `SkillBar` by **Create Skill Card Prefab**, or spawned at runtime from `SkillBarUI.cardPrefab` when the bar has no authored slots |
| `Prefabs/Enemies/EnemyBase.prefab` | Enemy `Rigidbody2D` + `CircleCollider2D` + Visual + AlertUI world-space canvas |
| `Prefabs/Enemies/EnemyMelee.prefab` | Prefab Variant + `EnemyMelee` + Melee stats + Dog flipbook (`EnemySpriteAnimator`) |
| `Prefabs/Enemies/EnemyRanged.prefab` | Prefab Variant + `EnemyRanged`, FirePoint, projectile + Ranged stats + Rabbit flipbook |
| `Prefabs/Enemies/EnemyTanker.prefab` | Prefab Variant + `EnemyTanker`, slam tuning + Tanker stats + Beetle flipbook (`EnemySpriteAnimator`, scale 0.68) |
| `Prefabs/Enemies/EnemyProjectile.prefab` | Rigidbody2D (gravity 0) + trigger Collider2D + `EnemyProjectile` |

The enemy assets are generated by **Tools > Roguelike Kit > Install Enemy AI**
(`EnemyAISetup`) — see [12 — Enemy AI](12-enemy-ai.md).

`BossEnemy` is the exception: it has no enemy prefab or stat asset. `BossEncounter` builds
the body from primitives at runtime when `Level_10` loads (see
[07 — UI Systems](07-ui-systems.md#bossencounter-final-level)); its animated visual comes
from `Resources/Boss/BossVisual.prefab` (Turtle art) and its intro / HUD bar / victory
screens come from `Resources/Boss/BossIntro.prefab`, `BossHealthBar.prefab` and
`BossVictory.prefab`. Its summoned minions are the shipped `EnemyMelee` / `EnemyRanged` /
`EnemyTanker` prefabs, referenced by `Resources/Boss/BossMinionCatalog.asset`.

## ScriptableObject assets

- `Resources/Upgrades/Stats/` — one `Upgrade_*.asset` stat card per supported
  stat (values from `StatUpgradeDefinition`; the builder creates missing cards and
  re-syncs existing ones). These assets are what the draft shows, so their `icon`,
  name and description are live-tunable.
- `Resources/Upgrades/Active/` — three skill cards pointing at SkillData.
- `Resources/Skills/Skill_{Dash, BubbleShield, MultiShot}.asset` — tunable skill values
  (max level, cooldown, duration, effect). Runtime fallbacks exist when absent.
- `ScriptableObjects/Enemies/` — `EnemyStats_Melee`, `EnemyStats_Ranged` and
  `EnemyStats_Tanker` for the AI kit (values in [12 — Enemy AI](12-enemy-ai.md#2-stat-assets-already-included)).
  The installer creates missing assets and leaves existing tuning untouched.

## Packages (`Packages/manifest.json`)

| Package | Version |
| --- | --- |
| com.unity.render-pipelines.universal | 17.6.0 |
| com.unity.inputsystem | 1.20.0 |
| com.unity.ugui | 2.6.0 (TextMeshPro included) |
| 2D tooling | animation 16.0.0 · aseprite 6.0.0 · psdimporter 15.0.0 · sprite 1.0.0 · spriteshape 16.0.0 · tilemap 1.0.0 · tilemap.extras 9.0.0 · tooling 4.0.0 |
| com.unity.timeline | 6.6.0 |
| com.unity.visualscripting | 1.9.12 |
| com.unity.test-framework | 1.8.0 (no tests currently in the project) |
| com.coffee.ui-effect | git: `github.com/mob-sakai/UIEffect.git?path=Packages/src` |
| IDE / collaboration | rider 3.0.38 · visualstudio 2.0.26 · collab-proxy 2.13.6 |

## Project settings of note

- **Active Input Handling** = Input System Package (new Input System only).
- **Graphics** = URP (`UniversalRP.asset` with the 2D renderer).
- **Enter Play Mode Options** = enabled **without Domain Reload** — hence the
  `SubsystemRegistration` reset hooks in every manager and static-event class.
- **Editor version** = 6000.6.0f1.

## Build & run

- Play in-editor from any level scene (see [01 — Overview](01-overview.md#quick-start)).
- Standalone: **File > Build Profiles** (or Build Settings) — `MainMenu`, `Level_00`,
  `Level_01`, `Level_02`, `Level_03` and `Level_10` are listed and enabled; `MainMenu` is
  the entry scene.
- There is no command-line test suite; verification was done through automated
  standalone-player runs (results in the root README).
