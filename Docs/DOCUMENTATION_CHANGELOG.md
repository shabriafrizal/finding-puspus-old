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
