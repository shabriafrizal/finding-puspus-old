# Documentation Changelog

Every update to `Docs/` is recorded here, newest first. Maintained by the
`update-docs` skill (`.opencode/skills/update-docs`) whenever code under `Assets/`
changes.

Format per entry:

```text
## YYYY-MM-DD — <short title>
**Code changes:** <files or "n/a">
**Docs updated:** <files>
**Summary:** <what changed and why>
```

---

## 2026-11-26 — Damage numbers use the game's earth palette
**Code changes:** `Assets/Scripts/UI/FloatingDamageText.cs` (`DamageTextStyle.color` default warm white → `#D58D5A`), `Assets/Scripts/UI/FloatingDamageTextSystem.cs` (`criticalStyle.color` gold → `#643C29`)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Normal hits now pop in terracotta `#D58D5A` and criticals in dark brown `#643C29`, matching the game's palette instead of the previous warm-white/gold pair.

## 2026-11-25 — HUD stat readout is a proper two-column panel
**Code changes:** `Assets/Scripts/UI/StatsDebugUI.cs` (six rows: damage, speed, bullet speed, bullet size, crit chance/damage, max HP; values are newline-separated for a right-aligned column; new `labelsText` field sets the fixed left-hand labels), `Assets/Prefabs/UI/HUD.prefab` (`StatsText` is now a compact 300×160 right-aligned value column; new rounded `StatsPanel` plate and left-aligned `StatsLabels` text behind it, matching the card art)
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The stats readout was a 194×536 top-left text that wrapped one long line into a tall, ragged column. It is now a small rounded panel under the health bar with fixed labels on the left and right-aligned values, and it also shows bullet size — the one upgrade the old readout omitted.

## 2026-11-25 — Keybind rows show the equipped skill icon
**Code changes:** `Assets/Scripts/UI/SkillSlotPickerUI.cs` (per-slot `Icon` image resolved by name or built for the runtime fallback; a `PendingIcon` above the title shows the skill being equipped; `Refresh` fills both from `UpgradeLibrary.GetSkillIcon` and hides them when empty; slot labels are left-aligned with room for the icon), `Assets/Prefabs/UI/SkillSlotPicker.prefab` (three 48×48 slot `Icon` images plus a 96×96 `PendingIcon`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The equip/keybind menu listed slots as text only. Each row now shows the equipped skill's icon on the left, and equip mode shows the chosen card's icon above the title (the same art as the draft card and HUD badge), so players can tell the slots and the pending skill apart before rebinding or replacing them.

## 2026-11-25 — Keybind menu is an authored prefab nested in UpgradePanel
**Code changes:** `Assets/Prefabs/UI/SkillSlotPicker.prefab` (new — `Title`, `Subtitle`, `Slot_1..3` + `Key_1..3` buttons with labels, `Hint`, `Back`, root `SkillSlotPickerUI`), `Assets/Prefabs/UI/UpgradePanel.prefab` (inactive `SkillSlotPicker` prefab instance as the last child), `Assets/Scripts/UI/SkillSlotPickerUI.cs` (`BuildIfNeeded` assigns `panelRoot = gameObject` when unset, so an inactive authored instance works before its `Awake`), `Assets/Editor/SkillSlotPickerPrefabSetup.cs` (`PlaceInstance` reuses any picker already in the scene — including the `UpgradePanel` one — instead of adding a second Canvas instance)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/07-ui-systems.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Picking a new skill card opened an equip/keybind menu that only existed as runtime-built UI, so it could not be restyled. The menu now lives in `Assets/Prefabs/UI/SkillSlotPicker.prefab` and an inactive instance is nested in `UpgradePanel.prefab`, which every level already instances, so selecting a skill card shows the prefab-authored menu. The setup menu item still exists for scenes without the instance and no longer stacks a duplicate modal on the Canvas.

## 2026-11-25 — Skill card prefab restored after the HUD slots were removed
**Code changes:** `Assets/Prefabs/UI/SkillCard.prefab` (new — frame, panel, header, badge, icon/glyph/status/key text, cooldown shade and empty-slot crosses, all using `Assets/Art/UI/CardRounded.png`), `Assets/Art/UI/CardRounded.png` (new white 9-sliced rounded sprite, radius 22), `Assets/Prefabs/UI/HUD.prefab` (`SkillBarUI.cardPrefab` now points at `SkillCard.prefab`), `Assets/Scripts/UI/SkillBarUI.cs` (icon visibility now toggles the `Icon` object so the prefab can ship it hidden), `Assets/Editor/SkillCardPrefabSetup.cs` (rebuilds the card from a synthetic skeleton when `HUD.prefab` has no legacy `Slot_1` any more)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The card prefab was missing and `HUD.prefab`'s `SkillBar` had been emptied, so the HUD showed no active-skill cards. The prefab now exists as a real asset and the HUD's `SkillBarUI.cardPrefab` points at it, so three cards spawn at runtime (and the menu can still instance them for an in-editor preview). The new `CardRounded.png` keeps the rounded corner look without runtime-generated sprites. The setup tool no longer depends on the old authored `Slot_1`, so it can rebuild the prefab from this state.

## 2026-11-25 — Firing is free (no more per-shot HP cost)
**Code changes:** `Assets/Scripts/Player/PlayerChargeShooter.cs` (`quillHealthCost` default `5` → `0`; class summary now says quills are free unless the field is raised), `Assets/Prefabs/Player/RoguelikePlayer.prefab` (`quillHealthCost` override `5` → `0`)
**Docs updated:** `Docs/01-overview.md`, `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`, `README.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Shooting no longer drains the player's health. `quillHealthCost` stays as an opt-in tuning field: it defaults to 0, so a shot skips `PlayerStats.TrySpendHealth` entirely and the low-HP firing lock is gone; any prefab or asset that raises it keeps the old pay-per-quill behavior.

## 2026-11-25 — HUD skill icons come from the upgrade card
**Code changes:** `Assets/Scripts/Upgrades/UpgradeLibrary.cs` (`GetSkillIcon(SkillData)` with a `SkillType → Sprite` cache reset by `ResetCache()`), `Assets/Scripts/UI/SkillBarUI.cs` (`Refresh` draws `UpgradeLibrary.GetSkillIcon(slot.Skill)` instead of `SkillData.icon`), `Assets/Resources/Skills/Skill_*.asset` (icons restored to the `Resources/UI/Skills/Skill_*` sprites, now only the fallback)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Active-skill art lived in two assets — `UpgradeData.icon` for the draft card and `SkillData.icon` for the HUD — so changing a card left the HUD showing the old sprite. The HUD now resolves the icon through the skill's Active `UpgradeData` asset, so one icon per skill covers both views; `SkillData.icon` is only used when no card exists.

## 2026-11-25 — HUD skill cards are a prefab
**Code changes:** `Assets/Scripts/UI/SkillBarUI.cs` (`cardPrefab` field; cards bind their nested `Panel`/`Badge`/`CrossA`/`CrossB` children recursively and skip the runtime skin when the slot already has the prefab layers; legacy slots still get the code-built skin; `Image.enabled` now drives the empty-slot cross), `Assets/Editor/SkillCardPrefabSetup.cs` (new — **Tools > Roguelike Kit > Create Skill Card Prefab** builds `Assets/Prefabs/UI/SkillCard.prefab`, replaces `HUD.prefab`'s `Slot_1..3` with prefab instances and wires `SkillBarUI.cardPrefab`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/07-ui-systems.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `README.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The HUD's active-skill card was assembled by `SkillBarUI.BuildCard` at runtime, so changing its frame, panel, header, badge or text meant editing code. The card now lives in `Assets/Prefabs/UI/SkillCard.prefab`, instanced three times under `SkillBar`, and the script only fills in the icon/name/level/cooldown values; the prefab is the single place to restyle all cards. The new menu item builds the prefab from the current runtime look and upgrades `HUD.prefab`. Old scenes keep working: a slot without the prefab layers is skinned in code, and a missing slot is spawned from `cardPrefab` when one is assigned. The empty-slot cross had been assigned to a disabled `Image` and never showed; it now toggles `Image.enabled`.

## 2026-11-25 — Upgrade cards read their ScriptableObject assets
**Code changes:** `Assets/Resources/Upgrades/` (the 10 `UpgradeData` cards moved from `Assets/ScriptableObjects/Upgrades`; guids unchanged, so scene/prefab references still resolve), `Assets/Scripts/Upgrades/UpgradeLibrary.cs` (`GetDefaults()` now returns the `Resources/Upgrades` assets and keeps the in-memory 7 stats + 3 skills only as a fallback), `Assets/Editor/SkillSystemSetup.cs`, `Assets/Editor/RoguelikeDemoBuilder.cs` (asset folder constants)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `README.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Assigning a new `icon` in `Assets/ScriptableObjects/Upgrades` never reached the draft card: every scene has `contentVersion: 0`, so `UpgradeLibrary.GetPool` ignored the serialized pool and rebuilt the cards in memory with the old `Resources/UI/Skills/Stat_*` sprites. The card assets now live in `Resources/Upgrades` and `GetDefaults()` returns them, so the Inspector values (icon, name, description) are exactly what the card shows; the in-memory pool only covers projects that have no card assets.

## 2026-11-25 — Death ghost uses the boo ghost art
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (`SoulSize` 1.3 → 2.1 so the ghost reads at the old size through the art's wide transparent margins), `Assets/Resources/Particles/particle_soul.png` (replaced with `Assets/Art/Sprite/Enemy/boo ghost.png`; import meta unchanged)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The rising soul particle spawned by `HitParticles.SoulEscape` on death now uses the boo ghost sprite instead of the grey scream placeholder. The texture path and emitter setup are untouched, so no call sites changed.

## 2026-11-25 — Start loads Level_00; tanker slam always hits the player
**Code changes:** `Assets/Scripts/UI/GameFlowUI.cs` (`firstLevelSceneName` default `Level_00`), `Assets/Scenes/MainMenu.unity` (Start's `firstLevelSceneName` `Level_00`), `Assets/Scripts/Enemies/EnemyTanker.cs` (`Slam` overlaps all layers and always accepts the player, mask filters other damageables), `Assets/Editor/JamDemoSceneBuilder.cs`, `Assets/Editor/RoguelikeDemoBuilder.cs`, `Assets/Editor/JamStarterKitSetup.cs` (generated MainMenu/levels start at `Level_00`)
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** **Start** from the main menu now opens the tutorial `Level_00` instead of skipping to `Level_01`. Separately, the tanker's slam found nothing because `slamTargetMask` only listed the `Player` layer while the player collider sits on `Default`; the slam now queries every layer and always accepts the player, exactly like `EnemyProjectile`, with the mask still filtering other damageables.

---

## 2026-11-25 — Enemies and player play the new sprite sheets
**Code changes:** `Assets/Prefabs/Enemies/EnemyMelee.prefab` (Dog idle 8 / walk 8 / attack 8, `Visual` scale `0.55`, `attackWindUp=0.66`), `Assets/Prefabs/Enemies/EnemyRanged.prefab` (Rabbit 8 / 8 / 8, `Visual` scale `0.55`, `FirePoint` x `1.0`, `attackWindUp=0.66`), `Assets/Prefabs/Enemies/EnemyTanker.prefab` (Beetle idle 4 / walk 8 / attack 8, `Visual` scale `0.68`), `Assets/Resources/Boss/BossVisual.prefab` (Turtle idle 4 / walk 8 / attack 8, scale `0.59`), `Assets/Prefabs/Player/RoguelikePlayer.prefab` (cat-archer idle 4 / walk 8 / charge 2 (two deepest bow-draw attack frames) / attack 8 / reload 6 at 3 fps, `Visual` scale `0.61` under the 0.9 root → net `0.55`, matching the minions), `Assets/Art/Sprite/Player/Attack/cat-archer-sprite-sheet-attack.png.meta` (`spritePixelsToUnits` `100` → `70` so the smaller attack drawing matches the other player clips), `Assets/Scripts/Enemies/EnemySpriteAnimator.cs` and `Assets/Scripts/Demo/BossEncounter.cs` (doc comments only: old art names → Dog/Rabbit/Beetle/Turtle)
**Docs updated:** `README.md`, `Docs/01-overview.md`, `Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The old Cacing / Kelinci / Lele / Kura Kura frames and the old MC player frames were replaced by sliced sprite sheets. `EnemyMelee` now uses Dog, `EnemyRanged` Rabbit, `EnemyTanker` Beetle and the boss Turtle pirate; the player uses the cat-archer idle/walk/attack/reload sheets. The prefabs referenced deleted PNGs (every character showed a missing sprite), so all animator arrays now point at the new sub-sprites and `Visual`/`FirePoint` were rescaled to keep the old on-screen size. Melee and ranged wind-ups moved to 0.66 s so the 8-frame attack clips finish before walking resumes. The player has no dedicated charge sheet, so charge loops the two deepest bow-draw frames of the attack sheet, and the reload sheet runs at 3 fps to fill the 2 s reload. The attack sheet imports at 70 PPU (not 100) because its drawing is ~30% smaller, which stops the player shrinking when charging or attacking.

---

## 2026-11-19 — Skill HUD binds its controller after late setup
**Code changes:** `Assets/Scripts/UI/SkillBarUI.cs` (`Update` retries `FindAnyObjectByType<SkillSlotController>()` every 0.25 s while unbound, instead of giving up after `Awake`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** In Level_00 the skill bar bound to the player's `SkillSlotController` only once, in `Awake`. That controller is added by `StageUpgradeUI`, so when the bar ran first it never refreshed and kept the authored placeholder, so picking a skill showed no icon. The bar now keeps looking until it finds the controller, so picked skills show their icon in every level.

---

## 2026-11-19 — Scene music plays automatically
**Code changes:** `Assets/Scripts/Core/AudioManager.cs` (subscribes to `SceneManager.sceneLoaded` in `OnEnable`/`OnDisable`; `Start` plays the first scene's track; `MusicForScene` maps `MainMenu`→`Music_Lobby`, `Level_00`→`Music_Arena_Training`, `Level_01`–`09`→`Music_Arena_Stage1`–`9`, `Level_10`→`Music_BossStage`)
**Docs updated:** `Docs/03-core-systems.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Nothing ever called `PlayMusic`, so no BGM played. `AudioManager` now picks the track for each scene on load, so music starts from the main menu onward and changes per level. Stage tracks follow the level number (Level_01 uses Stage1). `Music_Arena_Stage10` has no level and is unused.

---

## 2026-11-19 — Gameplay sounds play from the audio library
**Code changes:** `Assets/Scripts/Enemies/EnemyBase.cs` (serialized `hurtSFX`/`deathSFX` removed; virtual `HitSound`/`DeathSound`/`AttackSound` library names), `EnemyMelee.cs`, `EnemyTanker.cs`, `EnemyRanged.cs`, `BossEnemy.cs` (per-archetype names; boss now plays `Boss_Attack` on each shot; tanker slam plays `Tank_Attack`), `Assets/Scripts/Player/PlayerStats.cs`, `PlayerHealth.cs` (hit plays `Player_Hit`), `PlayerChargeShooter.cs` (shot plays `Player_Attack`; serialized `fireSFX` removed). Player death keeps its `deathSFX` clip field because the library has no `Player_Die` entry.
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** Gameplay sounds now resolve through `AudioLibrarySO` by name, so the folder import drives them. Previously every script played an empty Inspector clip field, so nothing played even with the library set up.

---

## 2026-11-19 — Folder import covers range and generic enemy clips
**Code changes:** `Assets/Editor/AudioLibraryFolderImporter.cs` (`Prefix 1-4` files fill `Prefix1`…`Prefix4`; `Enemy_X` fills `Melee_X`/`Range_X`/`Tank_X` where empty; generic clips processed last)
**Docs updated:** `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The folder import now handles the current `Assets/Audio` files: the two `Music_Arena_Stage` ranges fill Stage1–9, and `Enemy_Walk`/`Enemy_Attack` fill the Melee, Ranged and Tanker entries. Specific clips always win over generic enemy clips.

---

## 2026-11-19 — Import audio clips from a folder
**Code changes:** `Assets/Editor/AudioLibraryFolderImporter.cs` (new: `Tools > Jam Starter Kit > Import Audio From Folder` assigns each clip in a chosen `Assets` folder to the `AudioLibrarySO` entry with the same file name, logs unmatched files)
**Docs updated:** `Docs/03-core-systems.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/DOCUMENTATION_CHANGELOG.md`, `README.md`
**Summary:** Audio clips can now be bulk-assigned from a folder instead of dragging each one onto its library entry. Matching is by exact file name, so `Player_Hit.wav` fills `Player_Hit`; range-named music such as `Music_Arena_Stage 1-4.mp3` and enemy clips without a matching entry are reported and still need manual assignment.

---

## 2026-11-19 — Bubble Shield uses dedicated bubble art
**Code changes:** `Assets/Scripts/Skills/SkillSlotController.cs` (`ShowShield()` loads `Resources/UI/ShieldBubble`, shield tint default now white @ 50% alpha, falls back to the square when the sprite is missing), `Assets/Resources/UI/ShieldBubble.png` (new)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`
**Summary:** The Bubble Shield visual no longer reuses the skill icon/white square placeholder; it loads the dedicated `ShieldBubble` sprite from `Resources`, keeping `shieldColor` and `shieldScale` as the tint and size controls.

---

## 2026-11-19 — ScriptableObject audio library + named audio API
**Code changes:** `Assets/Scripts/Core/AudioLibrarySO.cs` (new: grouped `AudioEntry` lists, O(1) dictionary cache, 33 template entries), `Assets/Scripts/Core/AudioNames.cs` (new: compile-time name constants), `Assets/Scripts/Core/AudioManager.cs` (rewritten: persistent singleton, library-name SFX overloads, 8-source pool, positional/looping SFX, crossfading music with same-track guard, warn-once validation, legacy clip overloads kept), `Assets/Scripts/Core/OptionsManager.cs` (mute PlayerPrefs keys + setters, `MinVolume=0`, public `ApplyVolumes`), `Assets/Scripts/UI/OptionsUI.cs` (optional mute toggles), `Assets/Editor/JamStarterKitSetup.cs` (creates/wires `Audio/AudioLibrary.asset`, auto-setup detects it)
**Docs updated:** `Docs/02-architecture.md`, `Docs/03-core-systems.md`, `Docs/07-ui-systems.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `README.md`
**Summary:** Audio is now data-driven: an `AudioLibrarySO` asset holds categorized, per-entry volume/pitch/loop settings and exposes an O(1) name lookup. `AudioManager` gained `PlaySFX(name)` (2D/3D/looping), `PlayMusic`/`StopMusic` crossfades, `StopSFX`, and a pooled SFX channel; the old clip overloads remain for existing scene scripts. Master/music/SFX mute toggles persist in `PlayerPrefs` and apply immediately, and the editor setup now generates and wires the library asset.

---

## 2026-11-19 — Boss max health raised to 500
**Code changes:** `Assets/Scripts/Demo/BossEncounter.cs` (`SpawnBoss` runtime `EnemyStatsSO` `maxHealth` 160 → 500)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`
**Summary:** The final boss now has 500 HP instead of 160, making the fight last longer.

## 2026-11-19 — Death souls and white smoke
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (new `[SoulEscape]` emitter and `SoulEscape(Vector3)` — one rising, fading ghost particle; smoke now uses the white `Particles/particle_smoke` texture and a white tint; shared `LoadTexture` cache; `TryCreate` gained a `spin` flag so only heal still tumbles), `Assets/Scripts/Enemies/EnemyBase.cs` and `Assets/Scripts/Demo/TrainingDummy.cs` (`SoulEscape` on death), `Assets/Resources/Particles/particle_soul.png` and `particle_smoke.png` (new art + sprite import metas)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`
**Summary:** Kills now release a ghost that drifts upward and fades, and the old grey placeholder puff was replaced by the supplied white cloud sprite. Both effects reuse the existing pooled emitters, so no per-death objects are allocated.

---

## 2026-11-19 — Runtime pools use the authored skill and icon assets
**Code changes:** `Assets/Scripts/Skills/SkillLibrary.cs` (default skills load `Resources/UI/Skills/Skill_*`), `Assets/Scripts/Upgrades/UpgradeLibrary.cs` (stat cards load `Resources/UI/Skills/Stat_{StatType}`, skill cards reuse `SkillData.icon`, `StatDamage` only as fallback), `Assets/Resources/Skills/` (SkillData assets moved here from `Assets/ScriptableObjects/Skills`), `Assets/Resources/UI/Skills/` (icon sprites moved here from `Assets/Art/UI`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`
**Summary:** The letters and placeholder star were not an icon problem but a loading problem: `SkillLibrary` scans `Resources/Skills` (the assets sat outside Resources), and every scene has `contentVersion: 0`, so `UpgradeLibrary` rebuilt the pool at runtime with the old fallback icon. The skill assets now live in `Resources/Skills` and both runtime builders load the real art, so HUD cards and draft cards show the supplied icons without re-stamping every scene.

---

## 2026-11-19 — Supplied art for every skill and stat card
**Code changes:** `Assets/Art/UI/Skills/` (10 icons: shield, multishot, dash + `Stat_*` for Max Health, Move Speed, Attack Damage, Crit Damage, Crit Rate, Bullet Size, Bullet Speed), `Assets/ScriptableObjects/Skills/*.asset` and `Assets/ScriptableObjects/Upgrades/Active/*.asset` / `Stats/*.asset` (icons assigned), `Assets/Scripts/UI/SkillBarUI.cs` (HUD icon 80×80)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`
**Summary:** Every skill and stat upgrade now shows its own supplied artwork on both the HUD skill cards and the draft cards. Attack Damage/Crit Damage share the starburst and Bullet Size/Crit Rate share the slash art, since eight illustrations cover ten upgrades. `Resources/UI/StatDamage` remains only the fallback for upgrades generated at runtime.

---

## 2026-11-19 — Skill icons replace the letter glyphs
**Code changes:** `Assets/Art/UI/Skills/Skill_Shield.png`, `Skill_Multishot.png`, `Skill_Dash.png` (new 256×256 icons + sprite metas), `Assets/ScriptableObjects/Skills/*.asset` (`icon` assigned), `Assets/ScriptableObjects/Upgrades/Active/*.asset` (same icons on the upgrade cards), `Assets/Scripts/UI/SkillBarUI.cs` (card icon now 94×94)
**Docs updated:** `Docs/06-upgrades-and-skills.md`
**Summary:** The HUD cards now show real skill art instead of the initial letter. The three icons live in one folder and are shared by the skill assets and their active upgrade assets, so the draft cards and the equipped-skill cards match; the letter remains only as a fallback for skills without an icon.

---

## 2026-11-19 — Skill HUD uses card UI
**Code changes:** `Assets/Scripts/UI/SkillBarUI.cs` (rewritten as three 160×220 cards: rounded frame, header tab with the skill name, beige panel with icon/letter + `Level n`, bottom keybind badge, cross on empty slots, vertical cooldown shade; card layers built at runtime), `Assets/Scripts/UI/SkillUIUtility.cs` (`RoundedSprite(int radius)` 9-sliced rounded-rect sprite with cache + domain-reload reset), `Assets/Prefabs/UI/HUD.prefab` (SkillBar 512×220 at y=80, slots 160×220, new card colour fields)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `README.md`
**Summary:** The skill HUD now matches the card mockup: each slot is a framed card with a name tab on top, an art/level panel, and a keybind badge on the bottom edge; empty slots show a dark crossed-out card. Layout is driven by `SkillBarUI` at runtime, so the authored `Slot_1..3` objects keep working without re-authoring the prefab.

---

## 2026-11-19 — Heal tint ping-pongs between two greens
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (new `HealTint(float time)` — `#5FE002` ↔ `#C4DBB4` ping-pong at `HealColorCycle=1` cycle/s; heal particles sample it at emission; the lifetime colour gradient override was removed so the sampled colour is exact), `Assets/Scripts/Combat/HealthPickup.cs` (pickup caches its `SpriteRenderer` and re-tints it from `HitParticles.HealTint(Time.time)` every frame)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`
**Summary:** Heal feedback now visibly changes colour instead of using a fixed palette. The drop and every sparkle it emits share one clock, so the sprite pulses `#5FE002` → `#C4DBB4` → back while the particles are born in whatever shade the pulse is passing through.

---

## 2026-11-19 — Heal colours form a siren gradient
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (per-particle heal tint is a random mix of saturated `(0.4, 1, 0.55, 0.9)` and pale `(0.78, 0.94, 0.82, 0.9)` green; the heal emitter's colour-over-lifetime now runs that same gradient instead of alpha only), `Assets/Scripts/Combat/HealthPickup.cs` (pickup tint `(0.35, 1, 0.55)` → low-saturation `(0.6, 0.92, 0.7)`)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`
**Summary:** Heal feedback no longer reads as one flat green. Each mote starts on a different point between a saturated siren green and a washed-out pale green and drifts toward the pale end as it fades, and the pickup sits at the pale end so the drop and the sparkles share one palette.

---

## 2026-11-19 — Heal pickup and heal sparkles use the heart sprite
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (the heal emitter loads `Resources/Particles/particle_heal`, assigns it to the material and spins particles ±360°/s with a random start angle; heal size 0.1 → 0.18), `Assets/Scripts/Combat/HealthPickup.cs` (pickup renders the same `Resources/Particles/particle_heal` sprite; the runtime-generated ring placeholder was deleted), `Assets/Resources/Particles/particle_heal.png` (new art + sprite import meta)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`
**Summary:** The heal drop is no longer a generated white ring. The same green-tinted heart sprite is both the pickup and the particle texture, and the rising glints rotate as they drift so the effect reads as spinning motes instead of dots.

---
**Code changes:** `Assets/Scripts/UI/SkillSlotPickerUI.cs` (binds the authored `Title`, `Subtitle`, `Slot_1..3`, `Key_1..3` and `Back` children by name; the runtime builder now only runs as the fallback), `Assets/Editor/SkillSlotPickerPrefabSetup.cs` (new — **Tools > Roguelike Kit > Create Skill Slot Picker Prefab** builds `Assets/Prefabs/UI/SkillSlotPicker.prefab`, instances it inactive under every `Level_*` Canvas and wires `StageUpgradeUI.slotPicker`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/07-ui-systems.md`, `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/11-extending-the-game.md`, `README.md`
**Summary:** The equip/keybind modal is now authored UI like the HUD, so its layout, wording, font and colours can be edited in Prefab Mode. `SkillSlotPickerUI` still builds the same panel at runtime when a scene has no instance, so scenes the installer never touched keep working.

---

## 2026-11-19 — Boss screens are authored prefabs
**Code changes:** `Assets/Scripts/Demo/BossEncounter.cs` (intro card, boss HP bar and victory screen are now instantiated from `Resources/Boss/BossIntro`, `BossHealthBar`, `BossVictory`; the victory button uses the prefab's own `GameFlowUI`; the runtime UI builders and `LoadMainMenu` were deleted), `Assets/Resources/Boss/BossIntro.prefab`, `BossHealthBar.prefab`, `BossVictory.prefab` (new)
**Docs updated:** `Docs/01-overview.md`, `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `README.md`
**Summary:** The final-boss UI is no longer generated in code, so its wording, layout, fonts and colours can be edited in Prefab Mode. `BossEncounter` still owns the flow (camera, fades, health binding, stats text) but instantiates the three prefabs and resolves `Fill`, `BossHealthValue`, `StatsBody`, `SkillsBody` and `Score` by child name; a missing prefab logs an error instead of throwing.

---

## 2026-11-19 — Tanker plays the Lele flipbook
**Code changes:** `Assets/Prefabs/Enemies/EnemyTanker.prefab` (adds `EnemySpriteAnimator` with the Lele idle/walk/attack frames, white sprite tint, Lele idle as the editor preview sprite, `Visual` scale `1.25` → `0.35`)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`
**Summary:** The tanker no longer renders as a colour-tinted placeholder. It plays the Lele (catfish-with-hammer) art from `Assets/Art/Sprite/Enemy/Lele/`: idle loops while standing, walk while roaming/chasing, and a one-shot attack clip during the slam wind-up. Wiring follows the Cacing/Kelinci variants, so `EnemyBase.SetVisualState` drives it with no code change.

---

## 2026-11-19 — Temporary upgrade-card icon
**Code changes:** `Assets/Scripts/Upgrades/UpgradeLibrary.cs` (both factory methods assign the `Resources/UI/StatDamage` sprite), `Assets/Resources/UI/StatDamage.png` (new starburst icon + import meta), all `Assets/ScriptableObjects/Upgrades/**` assets (icon guid swapped off `PlaceholderSquare`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`
**Summary:** Upgrade cards no longer fall back to the placeholder square or show no icon. The authored starburst is now the stand-in art for every stat and skill card, loaded from `Resources/UI/StatDamage` for the runtime default pool and referenced directly by the serialized upgrade assets; each card can be given its own icon later.

---

## 2026-11-19 — Boss bullet size trimmed
**Code changes:** `Assets/Scripts/Enemies/BossEnemy.cs` (`shotSize` 0.64 → 0.48)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The boss bullet is scaled to 75% of its previous size.

---

## 2026-11-19 — Boss bullet sprite swapped
**Code changes:** `Assets/Resources/Boss/BossProjectile.png` (new plug-shaped bullet art), `Assets/Resources/Boss/BossProjectile.png.meta` (`spritePixelsToUnits` 273 → 151 to keep the drawn bullet 1 unit wide)
**Docs updated:** `Docs/12-enemy-ai.md`, `Docs/DOCUMENTATION_CHANGELOG.md`
**Summary:** The boss now fires the plain plug-shaped bullet instead of the flame-tailed one. The import scale was recomputed from the new image's opaque bounds so the bullet keeps the same on-screen size; no code changed.

---

## 2026-11-19 — Bigger boss bullet, no bullet-vs-bullet hits
**Code changes:** `Assets/Scripts/Enemies/BossEnemy.cs` (`shotSize` 0.32 → 0.64), `Assets/Scripts/Player/Projectile.cs` (ignores `EnemyProjectile` colliders), `Assets/Scripts/Enemies/EnemyProjectile.cs` (ignores `Projectile` colliders)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`
**Summary:** The boss bullet is twice as big and player and enemy shots now pass through each other instead of one stopping or fading on the other.

---

## 2026-11-19 — Boss bullet art
**Code changes:** `Assets/Scripts/Enemies/EnemyShots.cs` (new `ShotSprite` loaded from `Resources/Boss/BossProjectile`, white tint for the art, pink square fallback, static-cache reset hook), `Assets/Resources/Boss/BossProjectile.png` (new bullet sprite + import meta)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`
**Summary:** Boss shots now render the authored bullet art instead of a pink square. The sprite is loaded once from `Resources/Boss/BossProjectile` and the old square remains only as the missing-asset fallback; prefab minion projectiles are untouched.

---

## 2026-11-19 — Squeeze & stretch on every UI button
**Code changes:** `Assets/Scripts/UI/UIButtonJuice.cs` (new), `Assets/Scripts/UI/SkillUIUtility.cs` (`CreateButton` attaches the juice)
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`
**Summary:** Every `Button` now springs between idle, hover and press scales. Hover stretches it wider, holding the mouse down squashes it flat and the release overshoots back. The component auto-attaches to all scene buttons on scene load (including buttons inside inactive panels and level-to-level loads) and to runtime-built buttons in `CreateButton`, and it runs on unscaled time so paused menus still animate.

---

## 2026-11-19 — Pause options page and restart confirmation
**Code changes:** `Assets/Scripts/UI/PauseMenuUI.cs` (new), `Assets/Scripts/UI/GameFlowUI.cs` (`restartSceneName="Level_00"`, `RestartRun()`), `Assets/Scripts/UI/OptionsUI.cs` (binds prefab-authored `Slot_n`/`Key_n` keybind rows), `Assets/Prefabs/UI/PausePanel.prefab` (Options button, full-screen `OptionsPanel` with authored keybinds, `ConfirmPanel`, `PauseMenuUI`)
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `README.md`
**Summary:** The pause menu now has an **Options** button that opens a prefab-authored page with the volume sliders, fullscreen toggle and the skill keybind rows (the runtime builder remains only as a fallback). **Restart Run** opens a confirmation dialog and then starts a fresh run from `Level_00`, clearing `RunState` and the score, instead of reloading the current level. `PauseMenuUI` keeps both sub-screens closed when the pause menu reopens.

---

## 2026-11-19 — Bullets stick to walls and fade
**Code changes:** `Assets/Scripts/Player/Projectile.cs` and `Assets/Scripts/Enemies/EnemyProjectile.cs` (`wallFadeTime`, wall hits snap to the `CircleCast` centroid, stop the body/collider and fade the sprites instead of destroying at once; the lifetime became a countdown while flying so the fade is never cut short)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`, `Docs/12-enemy-ai.md`
**Summary:** Hitting a wall no longer makes either bullet pop out of existence. The bullet rests flush against the surface so the impact reads clearly, holds that pose and fades its sprites out over `wallFadeTime` (5 s) before despawning. Damageable hits still remove the bullet immediately.

## 2026-11-19 — Squash & stretch and dash dust
**Code changes:** `Assets/Scripts/Player/PlayerVisualState.cs` (composed per-frame scale: walk squash, idle breathing, dash stretch, dash dust), `Assets/Scripts/Player/PlayerTopDownMovement.cs` (`IsDashing`, `DashDirection`), `Assets/Scripts/Enemies/EnemyBase.cs` (walk/idle squash and attack stretch composed with the hit pop), `Assets/Scripts/Combat/HitParticles.cs` (new `[DashDust]` emitter and `DashDust`)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`, `Docs/12-enemy-ai.md`
**Summary:** Player and enemies now use procedural squash & stretch: a walk bounce, a slow idle breath and — for the player's dash — a stretch along the dash axes. Dashing also kicks a short-lived dust puff off the feet, repeated while the dash lasts. All effects are composed into the single scale write that already handled the hit pop, so they cannot overwrite each other.

## 2026-11-19 — Kill reward becomes an absorbable health pickup
**Code changes:** `Assets/Scripts/Combat/HealthPickup.cs` (new), `Assets/Scripts/Combat/KillEvents.cs` (`Action<Vector3>` payload), `Assets/Scripts/Combat/HitParticles.cs` (`HealSparkles` emitter), `Assets/Scripts/Player/PlayerStats.cs` (spawns the drop instead of healing), `Assets/Scripts/Enemies/EnemyBase.cs` and `Assets/Scripts/Demo/TrainingDummy.cs` (report the death position)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`, `Docs/04-gameplay-player.md`, `Docs/02-architecture.md`, `Docs/12-enemy-ai.md`, `Docs/10-project-structure.md`, `README.md`
**Summary:** The per-kill `healthPerKill` heal is now a `HealthPickup` spawned at the death position: a runtime-generated green ring placeholder bobs in place, absorbs into the player within 4 units and heals on contact, with rising green sparkles while alive and a burst on collection. `KillEvents` carries the position so the drop lands where the target fell.

## 2026-11-19 — Death smoke burst
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (second reused emitter `[DeathSmoke]`, new `SmokeBurst`), `Assets/Scripts/Enemies/EnemyBase.cs` (smoke in `Die`), `Assets/Scripts/Demo/TrainingDummy.cs` (smoke on death)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`, `Docs/12-enemy-ai.md`
**Summary:** Dying enemies and training dummies now puff a grey smoke burst at the sprite centre. It reuses the `HitParticles` pooling pattern: one always-playing emitter, per-particle size/speed/lifetime, no allocation per death.

## 2026-11-19 — Movement slows while reloading
**Code changes:** `Assets/Scripts/Player/PlayerChargeShooter.cs` (`reloadMoveSpeedMultiplier=0.5`, applied in `StartReload`, kept by `ResetCharge` when the reload begins on the last shot, restored in `FinishReload`), `Assets/Scripts/Player/PlayerTopDownMovement.cs` (comment only)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`
**Summary:** Reloading now slows the player to 0.5× move speed (reusing the existing charge speed multiplier) instead of leaving full speed; firing locks attack input and slows movement until the magazine refills.

## 2026-11-19 — Reload bar wired to the player prefab
**Code changes:** `Assets/Scripts/UI/ReloadBarUI.cs` (new; polls `PlayerChargeShooter.IsReloading`/`ReloadProgress`, `fadeDuration=0.35`), `Assets/Prefabs/Player/RoguelikePlayer.prefab` (`ReloadBarUI` on `Canvas/ReloadingBar`, fill = `Reloading` image)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/07-ui-systems.md`, `Docs/04-gameplay-player.md`, `Docs/10-project-structure.md`, `README.md`
**Summary:** `ReloadingBar` existed in the player prefab with a filled image but no component driving it, so it never moved. `ReloadBarUI` now fills the bar with reload progress and fades the whole bar in while the magazine refills and out when it is ready.

## 2026-11-19 — Charge and reload use different poses
**Code changes:** `Assets/Prefabs/Player/RoguelikePlayer.prefab` (`chargeFrames` no longer
borrows `MC Reload 2`; it alternates the aim/strain attack poses), `Docs` note in
`Assets/Scripts/Player/PlayerVisualState.cs`
**Docs updated:** `Docs/04-gameplay-player.md`
**Summary:** The charge loop shared a reload frame, so charging and reloading looked like the
same animation. Charge now alternates the quill-aim and strained attack poses while Reload
keeps its three hand-to-face frames, making the two states read differently.

## 2026-11-19 — Reload plays like charge while moving
**Code changes:** `Assets/Scripts/Player/PlayerVisualState.cs` (`ClipFor(Reload)` always
returns `reloadFrames` when assigned, same as `ClipFor(Charge)`, instead of switching to the
walk clip while moving)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`
**Summary:** Reload now follows the same clip-selection logic as Charge: its own looping clip
plays for the whole reload even while the player walks, and the locomotion clip is only the
fallback when the reload clip is empty.

## 2026-11-19 — Slower player reload, dedicated charge loop
**Code changes:** `Assets/Scripts/Player/PlayerVisualState.cs` (new `chargeFrames` +
`chargeFramesPerSecond=4` / `reloadFramesPerSecond=5`, per-clip frame duration, reload now
loops instead of holding its last frame), `Assets/Prefabs/Player/RoguelikePlayer.prefab`
(charge clip = reload/quill-draw + strained attack poses, reload at 5 fps)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`
**Summary:** The reload flipbook now runs at half speed and loops for the whole 2 s reload
instead of freezing on its last frame, and Charge no longer reuses the idle/walk clip — it
plays a slower two-pose effort loop built from the existing quill-draw and strained-face
frames until dedicated charge art exists.

## 2026-11-19 — Player sprite flipbook
**Code changes:** `Assets/Scripts/Player/PlayerVisualState.cs` (new `idleFrames` /
`walkFrames` / `attackFrames` / `reloadFrames` clips + `framesPerSecond`, one-shot
attack/reload, charge fallback to the locomotion clip, `HasClips`), and
`Assets/Prefabs/Player/RoguelikePlayer.prefab` (new `Visual` child at scale 0.28 holding the
`SpriteRenderer`; the player's 15 art frames wired into `PlayerVisualState`;
`characterSprite` now points at the child)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`,
`Docs/10-project-structure.md`, `Docs/11-extending-the-game.md`, `README.md`
**Summary:** The player hedgehog now animates with real art instead of the teal tint
placeholder. Idle, walk, attack and reload each play their own frames; attack and reload
play once and hold, while charge (which has no art) reuses walk/idle and reload uses walk
while moving (so the standing pose only shows when standing still). The sprite moved to a
`Visual` child so the hit pop scales the art, not the collider. The tint colors remain as a
fallback for prefabs without clips.

## 2026-11-19 — Upgrade card labels trimmed to category
**Code changes:** `Assets/Scripts/UI/StageUpgradeUI.cs` (`GetCardLabel` returns just
`STAT` / `ACTIVE`; skill descriptions use `->` instead of `→`)
**Docs updated:** `Docs/06-upgrades-and-skills.md`
**Summary:** Cards no longer append `• NEW` or `• LV n → n+1` to the category label;
the label is the category only, freeing the header for the upgrade name. The arrow glyph
was also swapped for ASCII `->` because the project's card font has no `→`/`•` glyphs and
silently rendered them as spaces.

## 2026-11-18 — Boss scaled up slightly
**Code changes:** `Assets/Scripts/Demo/BossEncounter.cs` (`BossVisualScale` 1.2× on the Kura
Kura visual, collider radius 0.9 → 1.05), `Assets/Scripts/Enemies/BossEnemy.cs`
(`muzzleOffset` 1.6 → 1.9 so shots clear the bigger body)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`
**Summary:** The boss now instantiates its visual at 1.2× the authored prefab scale (and the
missing-art fallback square grows to match), with a slightly larger hitbox and muzzle offset.

## 2026-11-18 — Boss plays the Kura Kura flipbook
**Code changes:** `Assets/Resources/Boss/BossVisual.prefab` (new: `SpriteRenderer` +
`EnemySpriteAnimator` with the Kura Kura idle 1–4 / walk J1–J5 / attack 1–3 frames, scale
0.42), `Assets/Scripts/Demo/BossEncounter.cs` (new `CreateBossVisual` loads the prefab via
`Resources.Load` and keeps the white-square fallback), `Assets/Scripts/Enemies/EnemyBase.cs`
(looks up the animator with `GetComponentInChildren`), `Assets/Scripts/Enemies/EnemySpriteAnimator.cs`
(falls back to the parent `Rigidbody2D` when it sits on a visual child)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`,
`Docs/05-combat-and-enemies.md`, `Docs/10-project-structure.md`, `README.md`
**Summary:** The final boss no longer renders as a purple square: `BossEncounter` instantiates
`Resources/Boss/BossVisual.prefab`, which carries the Kura Kura art and its three clips, so
`EnemyBase` states now drive idle, walk and attack animations (with the usual red hit flash).
The animator lives on the visual child, hence the parent-body and `GetComponentInChildren`
fallbacks; the old tinted square remains as the missing-asset fallback. While editing the
enemy docs, `maxLiveMinions` was corrected to 4 (code value) and the Cacing idle clip names to
`1–4`.

## 2026-11-18 — GoalZone off-screen arrow
**Code changes:** `Assets/Scripts/Demo/GoalZone.cs` (runtime HUD arrow when the exit is
off-screen, pulse scaling, rotation toward the exit, generated triangle placeholder)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`
**Summary:** Once `StageController` unlocks the exit, `GoalZone` builds a HUD arrow on the
shared canvas and points it at the exit whenever the exit is off-screen, pulsing its scale.
The arrow hides when the exit is visible, during pause, or after the zone fires. An
`arrowSprite` drawn pointing up can be assigned; until then a generated triangle is used.

## 2026-11-18 — Boss summons random prefab minions and shoots less
**Code changes:** `Assets/Scripts/Enemies/BossEnemy.cs` (summon wave on each idle breather,
prefab instantiation, minion list/pruning), `Assets/Scripts/Enemies/BossMinionCatalog.cs`
(new: Resources-loaded prefab list), `Assets/Resources/Boss/BossMinionCatalog.asset` (new:
references `EnemyMelee`, `EnemyRanged`, `EnemyTanker`), `Assets/Scripts/Enemies/EnemyShots.cs`
(new: runtime boss bullet builder), `Assets/Scripts/Enemies/EnemyBase.cs`
(`SetStatsForRuntime` is now public), `Assets/Scripts/Demo/BossEncounter.cs` (boss cooldown
0.32 → 0.55)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`,
`Docs/05-combat-and-enemies.md`, `Docs/01-overview.md`, `Docs/10-project-structure.md`,
`README.md`
**Summary:** Every idle breather now summons 1–2 random minions from the shipped
`EnemyMelee` / `EnemyRanged` / `EnemyTanker` prefabs (capped at 3 alive). The prefabs are
referenced by a `BossMinionCatalog` asset under `Resources/Boss`, so they keep their art,
stats, alert UI and projectiles without being moved or duplicated. The boss's own fire rate
was lowered (0.55 s cooldown, ~2 shots/s) so the minions carry more of the pressure.

## 2026-11-18 — Stats HUD refreshes after level load
**Code changes:** `Assets/Scripts/UI/StatsDebugUI.cs` (resolve `PlayerStats` through a helper and refresh again in `Start`)
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`
**Summary:** `PlayerStats.Awake` copies the carried `RunState` bonuses, but on a freshly loaded level the HUD's `OnEnable` can run first and paint the pre-upgrade values. The readout now refreshes once more in `Start`, after every `Awake`, so the stats text matches the upgrades carried into that level.

## 2026-11-18 - Kill reward: +10 HP per kill (dummies included)
**Code changes:** `Assets/Scripts/Combat/KillEvents.cs` (new global `EnemyKilled` broadcast),
`Assets/Scripts/Enemies/EnemyBase.cs` (`Die` raises it), `Assets/Scripts/Demo/TrainingDummy.cs`
(death raises it), `Assets/Scripts/Player/PlayerStats.cs` (`healthPerKill=10`, subscribes in
`OnEnable`)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/04-gameplay-player.md`,
`Docs/05-combat-and-enemies.md`, `Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`
**Summary:** Every kill now restores 10 HP to the top-down player, capped at max health.
Enemies and training dummies report the kill through one global `KillEvents.EnemyKilled`
event, so runtime-spawned targets (the boss) count without a scene scan. The reward is a
serialized `healthPerKill` field on `PlayerStats`, and the `SubsystemRegistration` hook
clears stale subscribers between Play sessions.

## 2026-11-18 - Tanker blocks piercing shots
**Code changes:** `Assets/Scripts/Combat/IDamageable.cs` (new `IProjectileBlocker` marker
interface), `Assets/Scripts/Player/Projectile.cs` (a blocker ends the shot even with
pierces left), `Assets/Scripts/Enemies/EnemyTanker.cs` (implements the interface)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`,
`Docs/04-gameplay-player.md`, `Docs/12-enemy-ai.md`, `Docs/11-extending-the-game.md`,
`Docs/10-project-structure.md`
**Summary:** A piercing bullet that hits an `EnemyTanker` still damages it but stops there
instead of continuing to enemies behind it. Every other damageable keeps the old pierce
behavior, so only the heavy archetype trades reach for body-blocking.

## 2026-11-18 — Boss close-up, idle phases, easier tuning and HUD boss bar
**Code changes:** `Assets/Scripts/Demo/BossEncounter.cs` (Cinemachine close-up intro, player
control lock, post-cutscene idle delay, large HUD boss bar, easier boss stats),
`Assets/Scripts/Enemies/BossEnemy.cs` (`BeginFight`, idle/rest cycle, predictable movement,
colour state feedback, slower shots)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`, `Docs/07-ui-systems.md`,
`Docs/05-combat-and-enemies.md`, `Docs/01-overview.md`, `README.md`
**Summary:** The Level_10 intro now pans/zooms the Cinemachine rig to a boss close-up while
the player is locked, then pulls back. The boss starts in a real Idle state, waits a beat
after the cutscene, cycles 4.5 s attack phases with 1.4 s idle breathers, moves in a simple
in/out/orbit pattern, and uses player-style colour states. Difficulty dropped (160 HP, 6
damage, 0.32 s cooldown, slower bullets), and a 1000×64 boss health bar with name and
current/max HP is built at the top of the HUD for this level only.

## 2026-11-18 — Enemy stutter fix and Y-based character layering
**Code changes:** `Assets/Scripts/Core/SpriteYSorter.cs` (new) · `EnemyBase.cs`
(`FacingFlipDeadzone` 0.15, remembered `avoidanceSide`, runtime sorter) ·
`PlayerTopDownMovement.cs` (body + gun sorters) · `TrainingDummy.cs` (sorter) ·
`EnemyAlertUI.cs` (`sortingOrder` 210) · `BossEnemy.cs` (shot order 180) ·
`EnemyHealthBarUI.cs` (canvas 200) · `FloatingDamageTextSystem.cs` (canvas 300) ·
`HitParticles.cs` (190) · `SkillSlotController.cs` (bubble 175) ·
`Assets/Prefabs/Enemies/EnemyBase.prefab`, `Assets/Prefabs/Enemies/EnemyProjectile.prefab`,
`Assets/Prefabs/Projectiles/Projectile.prefab` · `Assets/Editor/EnemyAISetup.cs`,
`Assets/Editor/RoguelikeDemoBuilder.cs`
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`,
`Docs/05-combat-and-enemies.md`, `Docs/07-ui-systems.md`,
`Docs/10-project-structure.md`, `README.md`
**Summary:** Two fixes. (1) Enemies no longer stutter left/right: the sprite only mirrors on X
when the horizontal component of the aim is meaningful (0.15 deadzone), and the `CircleCast2D`
wall slide keeps the side it chose when it hits a wall head-on instead of flipping the tangent
each frame. (2) The player, enemies and training dummies now share one Y-sorted order band
(`SpriteYSorter`, `CharacterBaseOrder` 100, 8 orders per unit) so a character standing lower on
screen draws in front, replacing the fixed player 10 / enemy 5 orders. The player's gun sorts
one order above the body, and all world-space HUD moved above the band: health bars 200, alert
icons 210, damage text 300, hit particles 190, shield bubble 175, bullets 180.

## 2026-11-18 — Training dummy hit reaction
**Code changes:** `Assets/Scripts/Demo/TrainingDummy.cs` (`hitFlashColor`, `hitFlashDuration`
= 0.1, `hitScale` = 1.15, `hitTiltAngle` = 12, `hitAnimationDuration` = 0.15, `Update` feedback
tick)
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`
**Summary:** Training dummies now react to every hit like enemies do: a red blink over the
health tint, a small scale pop, and a Z tilt that returns to the rest pose. The tilt leans
away from the incoming knockback direction when the damage payload carries one and
alternates sides otherwise.

## 2026-11-18 — Passive player health regeneration
**Code changes:** `Assets/Scripts/Player/PlayerStats.cs` (`regenAmount` = 1, `regenInterval` = 5,
`Update` timer calling `Heal`)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`
**Summary:** The roguelike player now regenerates 1 HP every 5 seconds while injured. The
timer only counts below max health (so a hit always starts a fresh 5 s wait), stops when
dead, and freezes during pauses because it advances with `Time.deltaTime`.

## 2026-11-18 — Level_10 final boss with cutscene and victory summary
**Code changes:** `Assets/Scripts/Enemies/BossEnemy.cs` (new), `Assets/Scripts/Demo/BossEncounter.cs`
(new), `Assets/Scripts/Enemies/EnemyBase.cs` (`SetStatsForRuntime`, `SetStateColors`),
`Assets/Scripts/Enemies/EnemyStatsSO.cs` (`CreateRuntime`),
`Assets/Scripts/Demo/StageController.cs` (`RewardOnClear`),
`Assets/Scenes/Level_03.unity` (`GoalZone.nextSceneName = Level_10`)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`,
`Docs/12-enemy-ai.md`, `Docs/07-ui-systems.md`, `Docs/01-overview.md`,
`Docs/10-project-structure.md`, `README.md`
**Summary:** `Level_10` now auto-spawns a runtime-built final boss (`THE WARDEN`, 320 HP,
strafing ranged AI, ~5 shots/s), plays a letterboxed title-card cutscene before the fight,
and on its death shows a frozen victory summary (stats, skills/keybinds, score/time) whose
Main Menu button returns to `MainMenu`. The final level turns the stage upgrade draft off
through `StageController.RewardOnClear`, and the boss needs no prefab or authored stat asset.
`Level_03`'s `GoalZone` now points at `Level_10`, so the boss is the campaign finale.

## 2026-11-18 — Pierce hits deal half damage
**Code changes:** `Assets/Scripts/Player/Projectile.cs` (`PierceDamageMultiplier` = 0.5,
per-hit damage in `ProcessCollider`)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`
**Summary:** A piercing bullet's first target still takes the full rolled `Damage`; each
enemy pierced after that takes half of it, so High-tier shots trade per-target damage for
reach.

## 2026-11-18 — Hedgehog quills cost 5 HP per shot
**Code changes:** `Assets/Scripts/Player/PlayerChargeShooter.cs` (`quillHealthCost` = 5,
cost gate before charging/firing), `Assets/Scripts/Player/PlayerStats.cs`
(`TrySpendHealth(float)`)
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`,
`Docs/01-overview.md`, `README.md`
**Summary:** The player is now framed as a hedgehog whose shots are her quills: each shot
spends 5 HP once (Multi Shot included), bypassing i-frames and Bubble Shield. A shot that
would reduce her to 0 HP is refused and cancels an in-progress charge, so her own quills
never kill her.

## 2026-11-18 — Mochiy Pop P One becomes the default font
**Code changes:** `Assets/TextMesh Pro/Resources/TMP Settings.asset` (default font asset
+ material), scene/prefab TMP texts in `Assets/Scenes/MainMenu.unity`,
`Assets/Prefabs/UI/{HUD,PausePanel,GameOverPanel,UpgradePanel}.prefab`,
`Assets/Prefabs/Enemies/EnemyBase.prefab`, `Assets/Editor/JamSetupUtils.cs`
(`GetFont` fallback path)
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/10-project-structure.md`
**Summary:** All TextMeshPro text now renders in Mochiy Pop P One. Scene and prefab text
components reference `Assets/Font/MochiyPopPOne-Regular.asset` (and its material), and
`TMP Settings.defaultFontAsset` points at the same asset so runtime-created labels,
damage numbers and enemy health bars inherit it automatically.

## 2026-11-18 — Hit sparks on top of the flash/scale feedback
**Code changes:** `Assets/Scripts/Combat/HitParticles.cs` (new shared burst emitter),
`Assets/Scripts/Player/PlayerVisualState.cs` and `Assets/Scripts/Enemies/EnemyBase.cs`
(burst on hit)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`,
`Docs/04-gameplay-player.md`, `Docs/10-project-structure.md`
**Summary:** Every hit now also emits an 8-particle spark burst tinted with the hit colour.
`HitParticles` keeps one always-playing emitter alive and pushes particles through
`Emit`, so hits create no GameObjects; the material is built at runtime from the URP 2D
sprite shader and the whole helper degrades to a no-op if that shader is unavailable.

## 2026-11-18 — Hit feedback: red flash + scale pop for player and enemies
**Code changes:** `Assets/Scripts/Enemies/EnemyBase.cs` (hit-flash/scale timers,
`PlayHitFeedback`/`UpdateHitFeedback`, `SetVisualState` now tints through `TintFor`),
`Assets/Scripts/Player/PlayerStats.cs` (calls `PlayerVisualState.Flash()` on damage),
`Assets/Scripts/Player/PlayerVisualState.cs` (`Flash()`, hit tint blend, scale pop)
**Docs updated:** `Docs/09-api-reference.md`, `Docs/04-gameplay-player.md`,
`Docs/05-combat-and-enemies.md`, `Docs/12-enemy-ai.md`
**Summary:** Taking a hit now flips the sprite red for 0.1 s and pops it to 1.2x (player
1.12x) for 0.15 s before returning to the state color and authored scale. Enemies own the
feedback in `EnemyBase` so sprite-animated and placeholder archetypes both react; the
player's `PlayerStats` triggers it through `PlayerVisualState.Flash()`.

## 2026-11-18 — Enemy sprite animation (Cacing / Kelinci)

**Code changes:** `Assets/Scripts/Enemies/EnemySpriteAnimator.cs` (new flipbook player:
idle/walk/attack frame arrays, `framesPerSecond=12`, `walkSpeedThreshold=0.15`, one-shot
attack, death freeze); `Assets/Scripts/Enemies/EnemyBase.cs` (`SetVisualState` forwards to
the animator when present and skips the color tint); `Assets/Prefabs/Enemies/EnemyMelee.prefab`
(Cacing frames, `Visual` scale `0.28`, `attackWindUp=0.42`);
`Assets/Prefabs/Enemies/EnemyRanged.prefab` (Kelinci frames, `Visual` scale `0.28`, `FirePoint`
x `1.9`, `attackWindUp=0.42`).
**Docs updated:** `README.md`, `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`,
`Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`.
**Summary:** The melee enemy (Cacing) and ranged enemy (Kelinci) now animate with the art in
`Assets/Art/Sprite/Enemy/` instead of the red/purple placeholder tint. Animation follows the
existing `EnemyVisualState` so idle roams, chases, attacks and deaths all use the right frames;
archetypes without art keep the tint fallback.

---

## 2026-11-18 — Charge bar moved onto the player + fade in/out

**Code changes:** `Assets/Scripts/UI/ChargeBarUI.cs` (`fadeDuration=0.35`, runtime
`CanvasGroup`, hidden at start, fades in while charging / out on release, tier tinting
removed so the fill keeps its white color);
`Assets/Prefabs/Player/RoguelikePlayer.prefab` (`ChargeBarUI` on `Canvas/ChargingBar`, fill =
`Charging` image); `Assets/Prefabs/UI/HUD.prefab` (ChargeBar object inactive, `ChargeBarUI`
component disabled so it cannot fade the whole HUD).
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/09-api-reference.md`.
**Summary:** The charge bar now renders on the player prefab's world-space canvas instead of
the HUD, so it follows the player. It is invisible while idle, fades in when the player holds
the fire button, and fades back out as soon as the shot is released.

---

## 2026-11-18 — Carry player health between levels

**Code changes:** `Assets/Scripts/Core/RunState.cs` (`CaptureHealth` / `TryGetHealth`, reset
clears health), `Assets/Scripts/Player/PlayerStats.cs` (`Awake` restores carried health),
`Assets/Scripts/Demo/GoalZone.cs` (captures the player's health before loading the next
level).
**Docs updated:** `Docs/02-architecture.md`, `Docs/04-gameplay-player.md`,
`Docs/05-combat-and-enemies.md`, `Docs/06-upgrades-and-skills.md`,
`Docs/09-api-reference.md`, `README.md`.
**Summary:** `RunState` now stores the player's current health at the goal trigger, and the
next level's `PlayerStats` restores it clamped to the new max instead of always spawning at
full health. Shield charges and skill timers remain per-level; a new game still resets HP.

---

## 2026-11-18 — Enemy projectile hits reliably + 3× speed

**Code changes:** `Assets/Scripts/Enemies/EnemyProjectile.cs` (per-step `CircleCast` sweep,
shared hit handling, player accepted regardless of the layer mask, `DamageInfo` knockback
preserved); `Assets/Scripts/Enemies/EnemyRanged.cs` (`projectileSpeedMultiplier = 3`);
`Assets/Prefabs/Enemies/EnemyRanged.prefab` (serialized multiplier). 
**Docs updated:** `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`,
`Docs/12-enemy-ai.md`.
**Summary:** Enemy bullets no longer tunnel through the player at high speed, and the
player layer can no longer be filtered out by `hitMask`; a connected hit still applies the
damage-scaled knockback. Ranged enemies now fire at 9 × 3 = 27 units/s by default, tunable
with `projectileSpeedMultiplier`.

---

## 2026-11-18 — Swept projectile collision for high bullet speeds

**Code changes:** `Assets/Scripts/Player/Projectile.cs` (`FixedUpdate` `CircleCast` sweep
from the previous physics position, shared `ProcessCollider`, `spent` guard, per-target
duplicate guard). The trigger callback stays as a fallback.
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/09-api-reference.md`.
**Summary:** Fast shots no longer tunnel through enemies between physics steps; each hit is
processed once, in order, and walls still stop the bullet.

---

## 2026-11-18 — UI panel prefab extraction tool

**Code changes:** `Assets/Editor/LevelUIPrefabSetup.cs` (new
`Tools > Roguelike Kit > Extract UI Prefabs` menu). It saves each Canvas child
(`HUD`, `PausePanel`, `GameOverPanel`, `UpgradePanel`) as a prefab under
`Assets/Prefabs/UI/`, gives button-bearing panels a local `GameFlowUI`, replaces the panels
in `Level_00`/`Level_01` with prefab instances, and re-points `SceneUIManager` /
`StageUpgradeUI` at them.
**Docs updated:** `Docs/07-ui-systems.md`, `Docs/08-editor-tooling.md`,
`Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `README.md`.
**Summary:** The four level UI panels are now generated as reusable prefabs, so editing a
panel updates both levels. The tool reuses existing prefabs and skips panels that are already
prefab instances. Run it once from the menu.

---

## 2026-11-18 — Enemy/player state placeholders, ammo & pierce, dummy prefab

**Code changes:** `Assets/Scripts/Enemies/EnemyBase.cs` (upright flip instead of visual
rotation, `EnemyVisualState` color tints, shared `attackWindUp` + movement lock, protected
`StartAttack`/`SetVisualState`, 2× player-hit knockback), `EnemyMelee.cs`
(`AnimationDealDamage()` hook), `EnemyTanker.cs` (own slam wind-up skips the shared delay),
`EnemyRanged.cs` (wind-up path); `Assets/Scripts/Player/PlayerChargeShooter.cs`
(`magazineSize=1`, `reloadDuration=2`, automatic reload, `OnFired`/`OnAmmoChanged`, pierce
hits), `Projectile.cs` (`maxHits` pierce, duplicate-hit guard), `PlayerTopDownMovement.cs`
(`CharacterSprite`), `PlayerStats.cs` (adds the visual component), `PlayerVisualState.cs`
(new color placeholder for idle/walk/charge/attack/reload); new
`Assets/Prefabs/Targets/TrainingDummy.prefab` (sprite + `BoxCollider2D` + component).
**Docs updated:** `Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`,
`Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`,
`README.md`.
**Summary:** Enemies no longer spin, use a wind-up before their hit and expose an Animation
Event hook for exact-frame damage; idle/walk/attack/die and the five player states are color
placeholders. The player now has one round with a 2 s automatic reload (movement free,
charging locked), and High-tier shots pierce up to three enemies. A reusable dummy prefab
with a collider was added.

---

## 2026-11-18 — Run persistence, damage-scaled hit knockback, Level_01 button targets

**Code changes:** `Assets/Scripts/Core/RunState.cs` (new static holder for stat bonuses and
the skill loadout), `Assets/Scripts/Stats/StatBlock.cs` (`CopyFrom`), 
`Assets/Scripts/Player/PlayerStats.cs` (restores bonuses in `Awake`, saves stat picks,
implements `IDamageableWithInfo` and applies `DamageInfo` knockback),
`Assets/Scripts/Skills/SkillSlotController.cs` (restores/saves slots and keybinds),
`Assets/Scripts/Enemies/EnemyBase.cs` (`DealDamage` helper with a damage-scaled push),
`Assets/Scripts/Enemies/EnemyMelee.cs`, `Assets/Scripts/Enemies/EnemyProjectile.cs`,
`Assets/Scripts/Core/GameManager.cs` (`StartNewGame` resets `RunState`). Scene: `Level_01`'s
Pause and Win Stage buttons got their missing `m_Target` references back.
**Docs updated:** `Docs/02-architecture.md`, `Docs/03-core-systems.md`,
`Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`,
`Docs/06-upgrades-and-skills.md`, `Docs/09-api-reference.md`,
`Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`, `README.md`.
**Summary:** Build progress now survives a level load: `RunState` carries stat bonuses and
the three skill slots, both restored by the next level's player. Enemy melee/ranged hits now
push the player away by `damage * 0.12` over 0.15 s, and the dead Pause/Win Stage buttons in
Level_01 were rewired to their `GameFlowUI` / `StageController` components.

---

## 2026-11-17 — Per-level loop: tutorial exit, both target types, GoalZone

**Code changes:** `Assets/Scripts/Demo/StageController.cs` (one `Start` scan for
`TrainingDummy` + `EnemyBase`, opens the reward once, unlocks `exitZone` on
`OnUpgradeApplied`, removed the serialized `dummies` array);
`Assets/Scripts/Demo/GoalZone.cs` (`nextSceneName`, loads the next level through
`GameManager.LoadLevel`, accepts `PlayerStats` or `PlayerHealth`, scene-view gizmo);
`Assets/Scripts/Core/GameManager.cs` (added `LoadLevel(string)`);
`Assets/Editor/LevelSceneOrganizer.cs` (works on any `Level_*`, script-named system
objects, groups enemies and the GoalZone); `Assets/Editor/RoguelikeDemoBuilder.cs`
(dropped the removed `dummies` serialization). Scenes: `Level_00` and `Level_01` now give
`StageController`, `LevelBootstrap` and `GoalZone` their own objects; `Level_00` exits to
`Level_01`; both levels are in Build Settings.
**Docs updated:** `Docs/01-overview.md`, `Docs/02-architecture.md`, `Docs/03-core-systems.md`,
`Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`,
`Docs/06-upgrades-and-skills.md`, `Docs/07-ui-systems.md`, `Docs/08-editor-tooling.md`,
`Docs/09-api-reference.md`, `Docs/10-project-structure.md`, `Docs/11-extending-the-game.md`,
`Docs/12-enemy-ai.md`, `README.md`.
**Summary:** The level flow is now one reusable contract: clear every dummy/enemy, draft one
card, then walk into the unlocked exit trigger. `StageController` no longer hard-codes
dummies (it handles Level_01 enemies too), `GoalZone` loads the configured next scene or
ends the run, and both level scenes follow the same single-responsibility object layout.

---

## 2026-11-17 — Skill bar HUD authored in the scene

**Code changes:** `Assets/Scripts/UI/SkillBarUI.cs` (removed `EnsureFor` runtime creation,
`Initialize`, `BuildIfNeeded` and the layout constants; `Awake` now binds the scene's
`Slot_1..3` children by name), `Assets/Scripts/Skills/SkillSlotController.cs` (removed the
`Start` call to `EnsureFor`).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/06-upgrades-and-skills.md`,
`Docs/07-ui-systems.md`, `Docs/02-architecture.md`, `Docs/11-extending-the-game.md`,
`AGENTS.md`.
**Summary:** The three-icon skill bar is now a scene object (`SkillBar` under `HUD` in
`Level_01`) instead of a runtime-built strip. `SkillBarUI` resolves `skillSlots` at `Awake`
and binds its `Icon`, `Glyph`, `Cooldown`, `Key`, `Name` and `Status` children, so the
runtime creation path and the `EnsureFor` self-healing example were removed from the docs.

---

## 2026-11-15 — Physics-driven enemy movement and knockback

**Code changes:** `Assets/Scripts/Enemies/EnemyBase.cs` (acceleration-limited `AddForce`
steering with `moveAcceleration=60` / `stopAcceleration=90`, `linearDamping` momentum bleed,
impulse knockback with `ForceMode2D.Impulse`, `StopMoving` now clears steering only,
mass applied in `Awake`); `Assets/Scripts/Enemies/EnemyStatsSO.cs` (`mass` 1, clamped
≥ 0.05); `Assets/Editor/EnemyAISetup.cs` and the three `EnemyStats_*.asset` files
(melee mass 1, ranged 0.85, tanker 2.5).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`,
`Docs/04-gameplay-player.md`, `Docs/01-overview.md`.
**Summary:** Replaced the manual knockback velocity layer with real physics momentum.
Enemies now steer through acceleration-limited forces, so impulses and enemy-vs-enemy
collisions are preserved instead of being overwritten every `FixedUpdate`. Knockback adds
a `ForceMode2D.Impulse` and lets the engine's `linearDamping` bleed it off during the
stagger, with mass and resistance deciding how far each archetype travels. Stops remain
crisp through the higher `stopAcceleration`; docs and sample stat assets were updated.

---

## 2026-11-15 — Aim-driven Cinemachine camera follow target

**Code changes:** `Assets/Scripts/Player/AimCameraTarget.cs` (new: screen-space cursor
look-ahead, dead zone, world-unit clamp, `SmoothDamp`, pause/snap handling);
`Assets/Editor/AimCameraSetup.cs` (new: `Tools/Roguelike Kit/Install Aim Camera`,
idempotent `CinemachineBrain` + `CinemachineCamera` + `CinemachinePositionComposer` rig
installer).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/04-gameplay-player.md`,
`Docs/08-editor-tooling.md`, `Docs/10-project-structure.md`, root `README.md`.
**Summary:** Added an Enter-the-Gungeon-style camera target: the player stays near the
centre of the screen while the camera leads a bounded, smoothed distance toward the mouse
cursor. The lead is measured from the cursor's screen-space offset rather than a
world-space midpoint, so the camera cannot chase the cursor position it is itself moving.
The editor installer wires the Cinemachine rig on demand and preserves tuned values on
re-runs.

---

## 2026-11-15 — Damage commits aggro beyond detection range

**Code changes:** `Assets/Scripts/Enemies/EnemyBase.cs` (`aggroLeashBuffer`,
`CurrentDeaggroRadius`, `ExtendChaseLeash`, damage/alert leash pinning, `TakeDamage`
target resolution); `Assets/Scripts/Enemies/EnemyRanged.cs` (de-aggro uses the runtime
leash). No new fields on `EnemyStatsSO`; existing stat assets keep working.
**Docs updated:** `Docs/09-api-reference.md`, `Docs/12-enemy-ai.md`,
`Docs/05-combat-and-enemies.md`.
**Summary:** Fixed enemies that were shot from outside their detection radius flashing the
"!" and immediately returning to roaming. Taking damage now resolves the player, extends
the chase leash to `hitDistance + aggroLeashBuffer` (default 4) and enters `Standby`, so
`Attack` chases from any distance the enemy was hit from. Neighbour alerts pin the same
leash, the override is cleared on `Idle`, and a player who outruns the new leash can still
break aggro. Documented the runtime leash and added a snipe regression check.

---

## 2026-11-15 — Three-state enemy AI, one-shot alert indicator and variable knockback

**Code changes:** `Assets/Scripts/Enemies/EnemyBase.cs` (new `Idle/Standby/Attack/Dead`
FSM, idle roaming around the spawn point, indicator-gated standby hold, chase-and-attack
state, de-aggro, linear knockback layer, `ApplyKnockback`,
`OnAlertIndicatorShown`/`SetAlertIndicatorDuration`, roam gizmo);
`Assets/Scripts/Enemies/EnemyStatsSO.cs` (`roamRadius`, `roamSpeedMultiplier`, `roamPause`,
`deaggroRadius`, `knockbackResistance`); `Assets/Scripts/Enemies/EnemyRanged.cs` and
`EnemyTanker.cs` (renamed `UpdateAttack` hooks, no state bouncing on range/LOS loss);
`Assets/Scripts/Enemies/EnemyAlertUI.cs` (one-shot `Standby` show, pop-completion callback,
pop-duration reporting, `hideWhenAttacking`); `Assets/Scripts/Combat/DamageInfo.cs`
(optional knockback payload); `Assets/Scripts/Player/Projectile.cs` (tier knockback,
velocity-based impact direction, extra `Initialize` overload);
`Assets/Scripts/Player/PlayerChargeShooter.cs` (`enemyKnockbackDistances`,
`enemyKnockbackDuration`); `Assets/Editor/EnemyAISetup.cs` (new stat fields on generated
assets); the three `EnemyStats_*.asset` files (roam + knockback tuning).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`,
`Docs/12-enemy-ai.md`, `Docs/04-gameplay-player.md`, `Docs/01-overview.md`,
`Docs/11-extending-the-game.md`, root `README.md`.
**Summary:** Refactored the enemy brain into the requested strict three-state machine and
made the "!" a single edge-triggered event per alert. Idle now roams inside a spawn-centred
radius, Standby stops/turns and waits for the indicator's real pop duration before
committing, and Attack owns both chasing and striking so range/LOS changes can never replay
the icon. Added an optional knockback payload to `DamageInfo` so charge tiers push enemies
by different distances, with per-archetype resistance and a hit-stun window that denies
attacks. Updated every doc table, diagram, sample value and test checklist to match.

---

## 2026-11-15 — Enemy health bars for every EnemyBase archetype

**Code changes:** `Assets/Scripts/UI/EnemyHealthBarUI.cs` (EnemyBase binding, factory
overload, HealthChanged/Died subscriptions); `Assets/Scripts/Enemies/EnemyBase.cs`
(`showHealthBar`, automatic bar creation in `Awake`);
`Assets/Editor/RoguelikeDemoBuilder.cs` (menu now also covers `EnemyBase` scene objects).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/05-combat-and-enemies.md`,
`Docs/12-enemy-ai.md`, `Docs/08-editor-tooling.md`, `Docs/02-architecture.md`,
`Docs/07-ui-systems.md`, `Docs/11-extending-the-game.md`, root `README.md`.
**Summary:** Generalized the dummy health bar so every enemy archetype gets the same
floating bar automatically on spawn. `EnemyHealthBarUI` now supports both `TrainingDummy`
and `EnemyBase` targets, subscribing to `HealthChanged`/`Died` for the latter, and the
editor menu adds serialized bars for either target. Verified the full lifecycle (hidden
start, damage fill/text, 3.5 s fade, death hide, no duplicate bars) on Melee, Ranged and
Tanker players while keeping the dummy regression path intact.

---

## 2026-11-15 — Enemy AI prefabs, stat assets and installer

**Code changes:** new `Assets/Editor/EnemyAISetup.cs` (`Install`, `ConfigureLevelLayers`);
`JamSetupUtils.SetIntField`; new `Assets/Prefabs/Enemies/` (base, Melee/Ranged/Tanker
variants, projectile) and `Assets/ScriptableObjects/Enemies/` (3 `EnemyStatsSO` assets);
`ProjectSettings/TagManager.asset` gained Player/Enemy/Obstacle at 8/9/10;
`RoguelikePlayer.prefab` is on Player; Level_01 walls are on Obstacle.
**Docs updated:** `Docs/08-editor-tooling.md`, `Docs/09-api-reference.md`,
`Docs/10-project-structure.md`, `Docs/12-enemy-ai.md`, `Docs/01-overview.md`,
`Docs/05-combat-and-enemies.md`, root `README.md`,
`.opencode/skills/update-docs/references/doc-map.md`.
**Summary:** Turned the documented enemy setup into authored project content. A new menu
installs the layers, three stat assets and five prefabs (real variants, wired masks, fire
point and alert canvas) without overwriting existing tuning; a second menu re-applies
Player/Obstacle layers to Level_01. The player prefab and walls were moved to the new
layers so ranged LOS and projectile masks work out of the box.

---

## 2026-11-15 — 2D Melee / Ranged / Tanker enemy AI kit

**Code changes:** new `Assets/Scripts/Enemies/` (`EnemyStatsSO`, `EnemyBase` + `EnemyState`,
`EnemyMelee`, `EnemyTanker`, `EnemyRanged`, `EnemyProjectile`, `EnemyAlertUI`);
`PlayerStats` now implements `IDamageable` (`IsAlive => !IsDead`).
**Docs updated:** new `Docs/12-enemy-ai.md`; `Docs/README.md`, `Docs/01-overview.md`,
`Docs/04-gameplay-player.md`, `Docs/05-combat-and-enemies.md`, `Docs/09-api-reference.md`,
`Docs/10-project-structure.md`, `Docs/11-extending-the-game.md`, root `README.md`,
`.opencode/skills/update-docs/references/doc-map.md`.
**Summary:** Added a modular enemy brain with an enum FSM, ScriptableObject tuning, a
one-shot non-alloc alert broadcast (no re-broadcast loops), shared `IDamageable`/crit
damage, three archetypes, a lifetime projectile and an event-driven world-space `!` UI.
The requested 3D NavMesh design was adapted to the project's agreed 2D top-down scope:
`Rigidbody2D` + `CircleCast2D` steering and `Physics2D` queries replace `NavMeshAgent` and
3D physics; the enemy bullet is `EnemyProjectile` because `Projectile` is already the
player's gun. Docs include the layer/physics matrix, sample stat values, base prefab +
variant assembly, test checklist and troubleshooting.

---

## 2026-11-14 — Mouse buttons and wheel can trigger skills

**Code changes:** new `Assets/Scripts/Skills/SkillBinding.cs` (`SkillBinding` + `SkillBindingKind`
+ `SkillMouseButton`, `WasPressedThisFrame`); `SkillSlotController` stores `SkillBinding[]`
(`GetSlotBinding` / `SetSlotBinding` / `IndexOfBinding`); `SkillUIUtility` gained
`BindingLabel` / `ReadBindingInput` / `BindingInputResult`; `SkillBarUI`, `OptionsUI` and
`SkillSlotPickerUI` display and capture mouse/wheel bindings.
**Docs updated:** `Docs/09-api-reference.md`, `Docs/06-upgrades-and-skills.md`,
`Docs/07-ui-systems.md`, `Docs/01-overview.md`, `Docs/10-project-structure.md`, `README.md`.
**Summary:** Skill slots can now be bound to right / middle / extra mouse buttons or wheel
up/down in addition to keyboard keys. Left click stays reserved for shooting. The HUD badge
shows `RMB`, `MMB`, `M4`/`M5`, `W↑`/`W↓`; the reticle-free bind flow and duplicate-swap rule
are unchanged.

## 2026-11-14 — Skill UI disappeared with the faded intro

**Code changes:** `Assets/Scripts/UI/SkillUIUtility.cs` (`GetOrCreateCanvas` now prefers the
overlay canvas that owns `HUD`, else the lowest `sortingOrder`, instead of the first overlay
canvas it finds).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/07-ui-systems.md`.
**Summary:** `[SYSTEMS]` is instantiated before the scene loads and carries a full-screen
fade canvas (`sortingOrder 1000`) whose `CanvasGroup` fades from 1 to 0. The old canvas lookup
could pick that fade canvas, so the runtime skill bar (and the picker) were parented to it and
became invisible as the intro fade finished. Canvas selection now skips the fade overlay.

## 2026-11-14 — Multi Shot bullets no longer destroy each other

**Code changes:** `Assets/Scripts/Player/Projectile.cs` (`OnTriggerEnter2D` also ignores
other `Projectile` colliders).
**Docs updated:** `04-gameplay-player.md`, `05-combat-and-enemies.md`, `README.md`,
this changelog.
**Summary:** Multi Shot spawns every bullet on the same fire point. Because the projectile
trigger destroyed itself on *any* hit, the overlapping bullets killed each other on the
first physics step and appeared to vanish. Projectiles now ignore each other.

## 2026-11-14 — Restored missing skill and upgrade ScriptableObjects

**Code changes:** n/a (asset-only). Added `Assets/Resources/Skills/Skill_{Dash, BubbleShield,
MultiShot}.asset`, `Assets/ScriptableObjects/Upgrades/Active/Upgrade_BubbleShield.asset`,
and `Stats/Upgrade_{BulletSpeed, BulletSize, CritDamage}.asset`; re-pointed the existing
`Upgrade_Dash` / `Upgrade_MultiShot` assets at their `SkillData` assets and fixed their
serialized `category` to `Active`.
**Docs updated:** `10-project-structure.md`, this changelog.
**Summary:** The skill data and several upgrade cards were only available through the
runtime fallbacks. They now exist as real assets in the documented folders
(`Resources/Skills` for `SkillData`, `ScriptableObjects/Upgrades` for cards), so the
values are editable in the Inspector.

## 2026-11-14 — Compact skill icons + keybinds in Options

**Code changes:** `Assets/Scripts/UI/SkillBarUI.cs` (rebuilt as three 150×150 bottom-center
icons with name/level/status text above and a cooldown fill; removed the KEYBINDS button and
click-to-rebind slots), `Assets/Scripts/UI/OptionsUI.cs` (runtime **SKILL KEYBINDS** rows with
key listening, `Esc` cancel, and pause-input lock).
**Docs updated:** `Docs/09-api-reference.md`, `Docs/06-upgrades-and-skills.md`,
`Docs/07-ui-systems.md`, `Docs/01-overview.md`, `Docs/02-architecture.md`,
`Docs/03-core-systems.md`, `README.md`.
**Summary:** The skill HUD now reads as three compact icons at bottom center instead of wide
bars, with the detail text above each icon. Key rebinding moved out of the HUD into the
pause/options panel, where `OptionsUI` builds the keybind column at runtime so it works on
scenes the editor installers never touched.

## 2026-11-14 — Crit Rate is flat +5% per pick

**Code changes:** `Assets/Scripts/Player/PlayerStats.cs` (`GetCritChance` adds the bonus
flat), `Assets/Scripts/Upgrades/StatUpgradeDefinition.cs`, `Assets/Scripts/Upgrades/UpgradeData.cs`,
`Assets/Editor/RoguelikeDemoBuilder.cs` (Crit Rate definition + re-sync existing assets),
new `Assets/ScriptableObjects/Upgrades/Stats/Upgrade_CritRate.asset`.
**Docs updated:** `06-upgrades-and-skills.md`, `04-gameplay-player.md`,
`09-api-reference.md`, `08-editor-tooling.md`, `10-project-structure.md`, `README.md`,
this changelog.
**Summary:** Crit Rate upgrades now grant a flat +5% chance instead of +30% of the 10%
base (10% → 15% → 20% …). Documented the additive exception, the `percentBonus`
semantics for Crit Rate, the builder's asset re-sync, and added the missing
`Upgrade_CritRate` ScriptableObject asset.

## 2026-11-14 — Initial documentation generation

**Code changes:** n/a (documentation-only commit)
**Docs updated:** all of `Docs/` created; `README.md` gained a Documentation section;
`AGENTS.md` created.
**Summary:** Generated the full documentation set for the existing codebase
(53 C# files: 47 runtime + 6 editor). Covered architecture, core systems, player,
combat, upgrades/skills, UI, editor tooling, a complete API reference, the project
structure map, and extension recipes. Added the reusable `update-docs` OpenCode skill
(`.opencode/skills/update-docs/`) with a doc map and a changed-code detection script so
future code changes automatically flow back into these docs.
