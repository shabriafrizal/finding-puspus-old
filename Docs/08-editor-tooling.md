# 08 — Editor Tooling

Editor-only code lives in `Assets/Editor` (compiles into `Assembly-CSharp-Editor`).
Everything is reachable from the **Tools** menu and is **idempotent**: builders create
what's missing and never overwrite values you already tuned.

## Menu items

| Menu item | Class | What it does |
| --- | --- | --- |
| **Tools > Jam Starter Kit > Setup Project** | `JamStarterKitSetup.SetupAll` | Creates `GameMixer.mixer` (Master/BGM/SFX + exposed volumes), `Audio/AudioLibrary.asset` with the template sound entries, `Resources/[SYSTEMS].prefab` with all managers, the legacy demo level, build settings, and MainMenu wiring |
| **Tools > Jam Starter Kit > Import Audio From Folder** | `AudioLibraryFolderImporter.Import` | Picks a folder inside `Assets`, then assigns each audio clip to the `AudioLibrary` entry with the same name (`Player_Hit.wav` → `Player_Hit`), `Music_Arena_Stage 1-4.mp3` → `Music_Arena_Stage1`…`4`, and `Enemy_Walk.wav` → `Melee_Walk`/`Range_Walk`/`Tank_Walk` where those are still empty. Overwrites that entry's clip; files with no matching entry are listed in the console |
| **Tools > Jam Starter Kit > Wire Main Menu Buttons** | `JamStarterKitSetup.WireMainMenuFromMenu` | Re-wires Start/Quit to `GameFlowUI` (interactive: reports what changed) |
| **Tools > Jam Starter Kit > Select [SYSTEMS] Prefab** | `JamStarterKitSetup.SelectSystemsPrefab` | Pings the prefab in the Project window |
| **Tools > Roguelike Kit > Build Level 01 (Roguelike)** | `RoguelikeDemoBuilder.BuildFromMenu` → `BuildAll` | Creates projectile/player prefabs, upgrade assets, and the full Level_01 arena + UI. **Only builds the scene when Level_01 is missing** — delete the scene first for a clean regeneration |
| **Tools > Roguelike Kit > Open Level 01** | `RoguelikeDemoBuilder.OpenTestScene` | Opens `Assets/Scenes/Level_01.unity` |
| **Tools > Roguelike Kit > Add Enemy Health Bars** | `RoguelikeDemoBuilder.AddEnemyHealthBarsToOpenScene` | Adds a serialized world-space `EnemyHealthBarUI` to every bar-less `TrainingDummy` or `EnemyBase` archetype in the open scene (undo-able, repeatable). `AddEnemyHealthBarsToLevel01()` is the batch entry point |
| **Tools > Roguelike Kit > Install Aim Camera** | `AimCameraSetup.InstallFromMenu` | Adds a `CinemachineBrain` to the main camera; reuses or creates `Aim Camera Target` (`AimCameraTarget`) and `CM Aim Camera` (`CinemachineCamera` + `CinemachinePositionComposer`, priority 10, ortho lens from the main camera, 0.25 damping). Re-runs only re-wire Follow and preserve tuned values. Marks the scene dirty; save it to keep the rig |
| **Tools > Roguelike Kit > Install Skill System** | `SkillSystemSetup.Install` | Creates the 3 `SkillData` assets in `Resources/Skills`, rebuilds the 7 stat + 3 skill `UpgradeData` assets, **deletes removed stats** (ProjectileSpeed, ChargeSpeed, LightFooted + empty Passive folder), adds `SkillSlotController` to the player prefab, and stamps `contentVersion` + the pool into Level_01's `StageUpgradeUI` |
| **Tools > Roguelike Kit > Install Enemy AI** | `EnemyAISetup.Install` | Adds the Player/Enemy/Obstacle user layers, creates the three `EnemyStatsSO` assets and the five enemy prefabs (base + Melee/Ranged/Tanker variants + projectile), and puts the player prefab on the Player layer. Missing assets only; existing tuning is preserved |
| **Tools > Roguelike Kit > Configure Enemy Layers In Level 01** | `EnemyAISetup.ConfigureLevelLayers` | Opens Level_01, puts every wall collider on `Obstacle` and the player instance on `Player`; saves only when something changed |
| **Tools > Organize Level Scene** | `LevelSceneOrganizer.OrganizeLevelScene` | Regroups the open `Level_*` Hierarchy by responsibility (Environment / Gameplay / Cameras / UI Canvas / EventSystem), gives gameplay scripts their own objects (`StageController`, `LevelBootstrap`, `GoalZone`) and leaves UI on the Canvas. Single Undo step, safe to re-run; refuses to run in Prefab Mode or on non-level scenes |
| **Tools > Roguelike Kit > Extract UI Prefabs** | `LevelUIPrefabSetup.ExtractUI` | Creates `Assets/Prefabs/UI/{HUD,PausePanel,GameOverPanel,UpgradePanel}.prefab`, gives each button-bearing panel a local `GameFlowUI`, and replaces the four panels in Level_00/Level_01 with prefab instances. Existing prefabs are reused; panels already instanced are skipped |
| **Tools > Roguelike Kit > Create Skill Slot Picker Prefab** | `SkillSlotPickerPrefabSetup.Create` | Creates `Assets/Prefabs/UI/SkillSlotPicker.prefab` from the runtime menu layout (generated sprite swapped for the builtin UI sprite), then gives each `Level_*` scene a `StageUpgradeUI.slotPicker` reference: it reuses the inactive instance nested in `UpgradePanel.prefab`, or adds one under the Canvas (last sibling) when the scene has none. Existing prefab and instances are reused |
| **Tools > Roguelike Kit > Create Skill Card Prefab** | `SkillCardPrefabSetup.Create` | Creates `Assets/Prefabs/UI/SkillCard.prefab` from the current HUD card layout (generated sprite swapped for the builtin UI sprite), then replaces `HUD.prefab`'s `Slot_1..3` with prefab instances and wires `SkillBarUI.cardPrefab`. Existing prefab and instances are reused |

All menu actions refuse to run while entering Play Mode.

## Auto-setup

`JamAutoSetup` (`[InitializeOnLoad]`, inside `JamStarterKitSetup.cs`) runs once per
editor session via `EditorApplication.delayCall`. When `[SYSTEMS].prefab`, the mixer, the
audio library or Level_01 is missing, it calls `SetupAll()` automatically. Skipped in batch
mode, while compiling/updating, or when entering Play Mode; guarded by a `SessionState` key.

## Builders

### JamStarterKitSetup (internal static)

Public surface: path constants (`SystemsPrefabPath`, `MixerPath`, `AudioLibraryPath`,
`MainMenuScenePath`, `LevelScenePath`, `PlayerPrefabPath`), `NeedsSetup()`, and the three menu
methods above. `CreateOrLoadAudioLibrary()` creates the asset with template entries, or adds
missing names to an existing one without touching assigned clips. Scene names are hard-coded:
`MainMenu`, `Level_01`.

### RoguelikeDemoBuilder (internal static)

Generates the self-contained roguelike level: upgrade assets
(`Assets/Resources/Upgrades`; existing assets are re-synced from the builder
definitions, missing ones are created), `Projectile.prefab` + `RoguelikePlayer.prefab`,
the Level_01 arena (floor/walls/global 2D light), dummies, cameras and the full UI
canvas. It puts `StageController` / `LevelBootstrap` on the Canvas and does not create a
`GoalZone`; after a clean rebuild, run **Tools > Organize Level Scene** and add the exit
trigger (see [05 — Combat](05-combat-and-enemies.md)). Path constants are public: `ScenePath`, `PlayerPrefabPath`, `ProjectilePrefabPath`,
`UpgradesFolder`.

### JamDemoSceneBuilder (internal static)

`Build(AudioMixer)` — the legacy platformer demo scene generator. Still used by
`SetupAll`; superseded by the roguelike builder for Level_01.

### AimCameraSetup (internal static)

`InstallFromMenu()` / `EnsureRig(Transform player, Camera camera)` — installs the
aim-driven follow rig described in [04 — Gameplay: The Player](04-gameplay-player.md#aimcameratarget).
`EnsureRig` returns the number of objects/components it created, so callers can skip saving
when nothing changed. It reuses the first `AimCameraTarget` and the `CM Aim Camera` object
(found by name); only a freshly created camera gets priority 10, the main camera's ortho
lens, and 0.25 damping, so re-running never overwrites values you tuned afterwards.

### SkillSystemSetup (public static)

`Install()` — see the table above. Key properties: creates assets only when missing
(existing assets get `SetDirty` + corrected references, **values are preserved**), wires
the scene's `StageUpgradeUI.upgradePool` with the asset pool, and stamps
`UpgradeLibrary.ContentVersion` so the scene uses its serialized pool instead of the
runtime `Resources/Upgrades` scan. The game runs fine without ever installing (the asset
scan and in-memory defaults cover everything); installing makes everything *editable as
assets*.

### EnemyAISetup (public static)

Path constants: `StatsFolder`, `PrefabsFolder`, `BasePrefabPath`, `MeleePrefabPath`,
`RangedPrefabPath`, `TankerPrefabPath`, `ProjectilePrefabPath`.

- `Install()` — reserves Player/Enemy/Obstacle layers (preferred indices 8/9/10), creates
  the three `EnemyStatsSO` assets (health, speed, roam, perception, combat and knockback
  fields) and five prefabs if missing, wires masks/fire point/alert references, then sets
  `RoguelikePlayer.prefab` to the Player layer. Existing assets are returned unchanged, so
  re-running preserves tuning.
- `ConfigureLevelLayers()` — opens `Level_01`, assigns the Obstacle layer to wall objects
  with a `Collider2D` and the Player layer to the player instance, then saves.

The prefab variants are saved with `PrefabUtility.SaveAsPrefabAsset` on a base-prefab
instance, which preserves the variant link. See [12 — Enemy AI](12-enemy-ai.md).

### LevelSceneOrganizer (public static)

`OrganizeLevelScene()` — see table. Works on any active `Level_*` scene, so the same
grouping can be applied to Level_00 and Level_01. Only splits `StageController` /
`LevelBootstrap` off the Canvas when they are still there, and reparents the `GoalZone`
into `Gameplay/Systems`. Implementation uses `Undo.RegisterCreatedObjectUndo` / grouping
so the whole reorganization is one `Ctrl+Z`.

### LevelUIPrefabSetup (public static)

`ExtractUI()` — see table. Opens both level scenes, saves existing work first, and writes
the four panel prefabs with `PrefabUtility.SaveAsPrefabAssetAndConnect`. After conversion,
`SceneUIManager` and `StageUpgradeUI` on the Canvas point at the prefab instances, and the
panel prefabs each own their `GameFlowUI`. Re-running is safe: existing prefab assets are
never overwritten and already-instanced panels are skipped.

### SkillSlotPickerPrefabSetup (public static)

`Create()` — see table. Builds the equip/keybind menu once with
`SkillSlotPickerUI.EnsureFor` inside a temporary scene, swaps `SkillUIUtility`'s generated
white sprite for the builtin `UISprite` (so the prefab references a real asset), and saves
`Assets/Prefabs/UI/SkillSlotPicker.prefab`. Each `Level_*` scene then gets a
`StageUpgradeUI.slotPicker` reference to the picker already nested in
`UpgradePanel.prefab`; only a scene without one gets an inactive `Canvas` instance
(last sibling).
The prefab is never overwritten afterwards — edit it in Prefab Mode; the runtime builder
stays as the fallback for scenes without an instance.

### SkillCardPrefabSetup (public static)

`Create()` — see table. Instantiates `Assets/Prefabs/UI/HUD.prefab`, copies its legacy
`SkillBar/Slot_1` (or starts from an empty card skeleton when that slot is already gone), and
runs `SkillBarUI.AuthorCards()` so the runtime card layers are authored under it; generated
`SkillUIUtility` sprites are swapped for the builtin `UISprite` so the prefab references real
assets. The result is saved as `Assets/Prefabs/UI/SkillCard.prefab`.
`HUD.prefab` is then opened with `PrefabUtility.LoadPrefabContents`: the three legacy slots are
replaced by prefab instances (`Slot_1..3`) and `SkillBarUI.cardPrefab` is wired, so editing the
card prefab updates all of them. Existing prefab and instances are reused; the runtime skin
stays as the fallback for scenes without the instances.

### AudioLibraryFolderImporter (public static)

`Import()` — see table. Needs `Assets/Audio/AudioLibrary.asset` (run **Setup Project** first).
Matching is exact and case-sensitive against `AudioLibrarySO` entry names, with two extra
patterns: `Prefix 1-4` expands to `Prefix1`…`Prefix4`, and `Enemy_X` fills the Melee/Range/Tank
`X` entries that have no clip. Generic `Enemy_` clips run last, so they never replace a clip
that a specific file already assigned.

## JamSetupUtils (internal static)

Shared helpers used by every builder:

| Helper | Purpose |
| --- | --- |
| `EnsureFolder(string)` | Creates `Assets/...` folders segment by segment |
| `BeginWorkScene(out previous, out createdTemp)` / `EndWorkScene(...)` | Open (or synthesize) a scene to build into, then restore the previous one |
| `SetObjectField` / `SetStringField` / `SetBoolField` / `SetFloatField` / `SetIntField` | `SerializedObject` field writers by property name |
| `GetOrCreatePlaceholderSprite()` | The 1×1 m white `Assets/Art/PlaceholderSquare.png` (`PlaceholderSpritePath`) |
| `GetBuiltinUISprite(string)` | Loads Unity's built-in UI sprites |
| `CreateCanvas(name)` / `CreateContainer(parent, name, startActive)` / `CreatePanel(parent, name, color, startActive)` | UI scaffolding |
| `Stretch(RectTransform)` | Anchor 0→1 stretch with zeroed offsets |

## Content versioning

Both `SkillLibrary` and `UpgradeLibrary` carry `ContentVersion = 2`. When the supported
stat/skill set changes: bump both constants, update `StatUpgradeDefinition.All` /
`SkillDefinition`, re-run **Install Skill System**, and stale scenes fall back to the
current asset pool automatically until re-stamped.
