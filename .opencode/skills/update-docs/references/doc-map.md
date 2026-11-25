# Doc Map — code → documentation

Maps every code area to the documents that describe it. When a file changes, update
**every** doc in its row. `API` = `Docs/09-api-reference.md` (almost always affected).

| Code path | Docs to check | Must stay in sync with |
| --- | --- | --- |
| `Assets/Scripts/Core/GameManager.cs` | API, `03-core-systems.md`, `02-architecture.md` | State list, event payloads, pause/time-scale rules, method table |
| `Assets/Scripts/Core/GameState.cs` | API, `02-architecture.md`, `03-core-systems.md` | Enum members everywhere states are listed |
| `Assets/Scripts/Core/Singleton.cs` | API, `02-architecture.md`, `03-core-systems.md` | Accessor/recovery semantics |
| `Assets/Scripts/Core/JamBootstrapper.cs` | API, `02-architecture.md`, `03-core-systems.md`, `10-project-structure.md` | `[SYSTEMS]` name constant, boot-sequence diagram |
| `Assets/Scripts/Core/SceneLoader.cs` | API, `03-core-systems.md`, `02-architecture.md` | Fade defaults (0.35/0.1), queue behavior |
| `Assets/Scripts/Core/AudioManager.cs` | API, `03-core-systems.md` | Method signatures, pool defaults (8), 3D distances (2/25), mixer group names BGM/SFX |
| `Assets/Scripts/Core/AudioLibrarySO.cs`, `AudioNames.cs` | API, `03-core-systems.md`, `10-project-structure.md` | Entry names/count (33), per-entry defaults, asset path `Assets/Audio/AudioLibrary.asset` |
| `Assets/Scripts/Core/OptionsManager.cs` | API, `03-core-systems.md` | PlayerPrefs keys, DefaultVolume 0.8, MinVolume 0, dB formula, mute flags |
| `Assets/Scripts/Core/SpriteYSorter.cs` | API, `07-ui-systems.md`, `12-enemy-ai.md` | CharacterBaseOrder 100, ordersPerUnit 8, HUD orders (bars 200, alert 210, damage text 300, particles 190, bullets 180) |
| `Assets/Scripts/Stats/*` | API, `06-upgrades-and-skills.md` | StatType members, additive formula |
| `Assets/Scripts/Combat/*` | API, `05-combat-and-enemies.md` | Interface signatures, DamageMode members, enemy code sample |
| `Assets/Scripts/Enemies/*` | API, `05-combat-and-enemies.md`, `12-enemy-ai.md`, root README | FSM states/transitions, serialized defaults, layer masks, prefab guide, sample SO values |
| `Assets/Scripts/Player/PlayerInputReader.cs` | API, `04-gameplay-player.md`, root README | Controls table, bindings, execution order −100 |
| `Assets/Scripts/Player/PlayerStats.cs` | API, `04-gameplay-player.md`, `06-upgrades-and-skills.md`, root README | Base stat values, events, invulnerability 0.5 s, Max Health heal rule |
| `Assets/Scripts/Player/PlayerTopDownMovement.cs` | API, `04-gameplay-player.md` | Aim/dash/knockback API and fallbacks |
| `Assets/Scripts/Player/PlayerChargeShooter.cs` | API, `04-gameplay-player.md`, `01-overview.md`, root README | Tier times (0.5/1.2), multiplier arrays, knockback distances, spread 12°, ChargeTier enum |
| `Assets/Scripts/Player/Projectile.cs` | API, `04-gameplay-player.md`, `05-combat-and-enemies.md` | lifeTime 3 s, Initialize signature, hit rules |
| `Assets/Scripts/Player/PlayerMovement.cs`, `PlayerHealth.cs` | API, `04-gameplay-player.md` ("legacy" sections), `10-project-structure.md` | Keep marked as legacy; defaults if changed |
| `Assets/Scripts/Skills/SkillDefinition.cs`, `SkillData.cs`, `SkillMath.cs` | API, `06-upgrades-and-skills.md`, root README skill table | Skill spec table (cooldown/duration/value/per-level/max), formulas |
| `Assets/Scripts/Skills/SkillLibrary.cs` | API, `06-upgrades-and-skills.md`, `08-editor-tooling.md` | ContentVersion, Resources/Skills path |
| `Assets/Scripts/Skills/SkillSlotController.cs` | API, `06-upgrades-and-skills.md`, `04-gameplay-player.md` | SlotCount 3, default keys, activation/effect behavior, key-swap rule |
| `Assets/Scripts/Upgrades/*` | API, `06-upgrades-and-skills.md`, root README | The seven stat cards + bonuses, ContentVersion, pool rules |
| `Assets/Scripts/Demo/TrainingDummy.cs` | API, `05-combat-and-enemies.md` | maxHealth 25, events, death behavior |
| `Assets/Scripts/Demo/StageController.cs` | API, `05-combat-and-enemies.md` | ForceWinStage, auto-find behavior |
| `Assets/Scripts/Demo/LevelBootstrap.cs`, `DamageOnTouch.cs`, `GoalZone.cs`, `DemoDebugButtons.cs` | API, `05-combat-and-enemies.md`, `10-project-structure.md` | Defaults (tick 0.8 s, onlyOnce), legacy marking |
| `Assets/Scripts/UI/StageUpgradeUI.cs`, `UpgradeCardUI.cs` | API, `06-upgrades-and-skills.md`, `07-ui-systems.md` | Draft flow, card labels/descriptions, pool filtering |
| `Assets/Scripts/UI/SceneUIManager.cs`, `GameFlowUI.cs`, `OptionsUI.cs` | API, `07-ui-systems.md`, root README (pause/menu notes) | Panel list, handler table, scene name defaults |
| `Assets/Scripts/UI/PlayerStatsUI.cs`, `PlayerHealthUI.cs`, `StatsDebugUI.cs`, `ChargeBarUI.cs` | API, `07-ui-systems.md` | Formats, tier colors, auto-find behavior |
| `Assets/Scripts/UI/FloatingDamageTextSystem.cs`, `FloatingDamageText.cs` | API, `05-combat-and-enemies.md` | Style tables (default vs critical), jitter 0.15, sorting 100 |
| `Assets/Scripts/UI/EnemyHealthBarUI.cs` | API, `05-combat-and-enemies.md` | hideDelay 3 s, fade 0.5 s, factory signature |
| `Assets/Scripts/UI/SkillBarUI.cs`, `SkillSlotPickerUI.cs`, `SkillUIUtility.cs` | API, `06-upgrades-and-skills.md`, `07-ui-systems.md` | Slot sizes/anchors, `SkillCard.prefab` binding + `cardPrefab` fallback, KeyLabel behavior, EnsureFor pattern |
| `Assets/Editor/JamStarterKitSetup.cs` (incl. `JamAutoSetup`) | API, `08-editor-tooling.md`, `10-project-structure.md`, root README | Menu item names, path constants, auto-setup behavior |
| `Assets/Editor/RoguelikeDemoBuilder.cs`, `JamDemoSceneBuilder.cs` | API, `08-editor-tooling.md` | Menu items, build-only-when-missing rule |
| `Assets/Editor/SkillSystemSetup.cs` | API, `08-editor-tooling.md`, root README | Install steps, deleted legacy assets list |
| `Assets/Editor/SkillSlotPickerPrefabSetup.cs`, `SkillCardPrefabSetup.cs` | API, `08-editor-tooling.md`, root README | Menu paths, prefab paths, reuse-on-rerun rule |
| `Assets/Editor/EnemyAISetup.cs` | API, `08-editor-tooling.md`, `12-enemy-ai.md`, `10-project-structure.md`, root README | Menu paths, layer indices, prefab/stat asset paths, missing-only behavior |
| `Assets/Editor/LevelSceneOrganizer.cs` | API, `08-editor-tooling.md`, root README | Menu path, group names, layout tree |
| `Assets/Editor/JamSetupUtils.cs` | API, `08-editor-tooling.md` | Helper list, PlaceholderSpritePath |
| `Packages/manifest.json` | `10-project-structure.md`, `01-overview.md` | Package table, Unity version notes |
| `ProjectSettings/*` (input, graphics, editor) | `10-project-structure.md` | Input handling mode, URP asset, build scene list |
| Scene/prefab/asset renames or moves | `10-project-structure.md`, root README tree, `01-overview.md` | Hard-coded path table |

## Global invariants (check on every run)

- File/type counts mentioned anywhere (e.g. "53 C# files") match reality.
- Root `README.md` "What is implemented" tree matches `Assets/` on disk.
- `Docs/10-project-structure.md` directory map matches disk.
- Every type mentioned in docs exists in code, and vice versa for public types
  (`grep -r "TypeName" Docs README.md` both ways).
- `Docs/DOCUMENTATION_CHANGELOG.md` gets one new entry per run that changed docs.
