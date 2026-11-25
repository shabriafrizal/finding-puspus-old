# 09 — API Reference

Public API surface of every type in `Assets/Scripts` and `Assets/Editor`. All types are
in the **global namespace**. Members are public unless noted. Serialized (Inspector)
fields are listed under *Config*.

> This file is kept in sync with the code by the `update-docs` skill. Last full pass:
> 2026-11-15 (enemy AI kit; see [DOCUMENTATION_CHANGELOG](DOCUMENTATION_CHANGELOG.md)).

---

## Core (`Assets/Scripts/Core`)

### `enum GameState`
`MainMenu` · `Playing` · `Paused` · `GameOver` · `Victory`

### `abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour`
| Member | Signature |
| --- | --- |
| Instance | `static T Instance { get; private set; }` — re-finds via `FindAnyObjectByType<T>()` when the cache is empty |
| Exists | `static bool Exists { get; }` |
| ResetInstance | `protected static void ResetInstance()` |
| Awake / OnDestroy | `protected virtual void Awake()` / `protected virtual void OnDestroy()` |

### `class GameManager : Singleton<GameManager>`
| Kind | Member |
| --- | --- |
| Events | `static event Action<GameState> OnStateChanged` · `static event Action<int> OnScoreChanged` |
| Properties | `GameState CurrentState { get; }` · `int Score { get; }` · `bool PauseInputEnabled { get; }` |
| Methods | `TogglePause()` · `Pause()` · `Resume()` · `SetState(GameState)` · `SetPauseInputEnabled(bool)` · `StartNewGame(string firstLevelSceneName)` (clears `RunState`) · `GoToMainMenu(string mainMenuSceneName)` · `LoadLevel(string sceneName)` · `RestartCurrentLevel()` · `AddScore(int)` · `ResetScore()` · `TriggerGameOver()` · `TriggerVictory()` |
| Config | `allowEscapeToggle = true` |

### `static class RunState`
Run-wide data that survives a level scene load: the additive stat bonuses and the three
skill slots (skill, level, keybinds). `GameManager.StartNewGame` resets it, and
`SubsystemRegistration` clears it between Play sessions.
`Reset()` · `CaptureBonuses(StatBlock)` / `ApplyBonuses(StatBlock)` ·
`CaptureLoadout(SkillSlotState[], SkillBinding[])` / `ApplyLoadout(SkillSlotState[], SkillBinding[])` ·
`CaptureHealth(float current, float max)` / `TryGetHealth(float maxHealth, out float current)`.

### `class SceneLoader : Singleton<SceneLoader>`
| Kind | Member |
| --- | --- |
| Properties | `bool IsTransitioning { get; }` |
| Methods | `LoadScene(string sceneName)` — queues the latest request during an active transition · `ReloadCurrentScene()` |
| Config | `fadeCanvasGroup` · `fadeDuration = 0.35` · `holdBlackDuration = 0.1` · `fadeInOnStart = true` |

### `class AudioManager : Singleton<AudioManager>`
| Kind | Member |
| --- | --- |
| Methods | `PlaySFX(string soundName)` · `PlaySFX(string, Vector3 worldPosition)` · `PlaySFX(string, bool loop)` · `PlaySFX(string, Vector3, bool loop)` · `PlayMusic(string musicName, float fadeDuration = 0.5f)` · `StopMusic(float fadeDuration = 0.25f)` · `StopSFX(string soundName)` · `PlaySFX(AudioClip clip, float volume = 1f, float pitchVariance = 0.08f)` · `PlaySFX(AudioClip[] clips, float volume = 1f, float pitchVariance = 0.08f)` · `PlayBGM(AudioClip clip, bool loop = true, bool restartIfSame = false)` · `StopBGM()` · `SetFallbackVolumes(float master, float bgm, float sfx)` |
| Config | `library` · `bgmSource` / `bgmSourceB` (crossfade pair) · `sfxPoolSize=8` · `sfxMinDistance=2` · `sfxMaxDistance=25` · `mixer` (groups resolved by name: BGM, SFX) |

### `class AudioLibrarySO : ScriptableObject`
| Kind | Member |
| --- | --- |
| Methods | `bool TryGetEntry(string soundName, out AudioEntry entry)` · `void RebuildCache()` · `void PopulateDefaults()` |
| Config | Six `AudioEntry[]` lists under Inspector headers: `playerSfx` · `meleeSfx` · `rangedSfx` · `tankSfx` · `bossSfx` · `music` |

Entries are cached into a `Dictionary<string, AudioEntry>` on first lookup and rebuilt after
domain reload / Inspector edits. `PopulateDefaults` (also on `Reset` and the asset context
menu) adds the 33 template names without changing existing clips.

### `class AudioEntry` *(serializable)*
| Kind | Member |
| --- | --- |
| Fields | `string name` · `AudioClip clip` · `float volume=1` · `float pitchVariation=0.05` · `bool loop` |

### `static class AudioNames`
Compile-time constants for every template entry: `Player_*` (4), `Melee_*` (4), `Range_*` (4),
`Tank_*` (4), `Boss_*` (4), and music `Music_Lobby`, `Music_Arena_Training`,
`Music_Arena_Stage1`..`Music_Arena_Stage10`, `Music_BossStage`.

### `class OptionsManager : Singleton<OptionsManager>`
| Kind | Member |
| --- | --- |
| Constants | `MasterKey="MasterVol"` · `BgmKey="BGMVol"` · `SfxKey="SFXVol"` · `MasterMuteKey="MasterMuted"` · `BgmMuteKey="BGMMuted"` · `SfxMuteKey="SFXMuted"` · `FullscreenKey="Fullscreen"` · `DefaultVolume=0.8f` · `MinVolume=0f` |
| Properties | `float MasterVolume { get; }` · `float BgmVolume { get; }` · `float SfxVolume { get; }` · `bool IsMasterMuted { get; }` · `bool IsBgmMuted { get; }` · `bool IsSfxMuted { get; }` · `bool IsFullscreen { get; }` |
| Methods | `SetMasterVolume(float)` · `SetBgmVolume(float)` · `SetSfxVolume(float)` · `SetMasterMuted(bool)` · `SetBgmMuted(bool)` · `SetSfxMuted(bool)` · `SetFullscreen(bool)` · `ResetToDefaults()` · `ApplyVolumes()` · `static float ToDecibels(float linearValue)` |
| Config | `mainMixer` |

### `static class JamBootstrapper`
| Kind | Member |
| --- | --- |
| Constants | `SystemsResourceName = "[SYSTEMS]"` |
| Methods | `private static void Execute()` — `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`; spawns the prefab when no `GameManager` exists |

### `class SpriteYSorter : MonoBehaviour`
Depth-sorts one world sprite by the Y of an anchor transform, so characters lower on
screen draw in front. The player, enemies and training dummies attach it at runtime with
`Attach(...)`; no prefab wiring is required.
| Kind | Member |
| --- | --- |
| Constants | `CharacterBaseOrder = 100` (shared order at Y = 0) |
| Static | `SpriteYSorter Attach(SpriteRenderer renderer, Transform anchor, int baseOrder)` — adds or reuses the component on the renderer's object |
| Config | `targetRenderer` (defaults to this object's `SpriteRenderer`) · `sortAnchor` (defaults to this transform) · `baseOrder=100` · `ordersPerUnit=8` |

`LateUpdate` writes `baseOrder - round(sortAnchor.y × ordersPerUnit)`. At the arena's Y
range that is the 36..164 band: above the floor, walls and bullets, below the world-space
HUD (health bars 200, alert icons 210, damage text 300). The player's gun uses
`CharacterBaseOrder + 1` so it stays one order above the body.

---

## Stats (`Assets/Scripts/Stats`)

### `enum StatType`
`MaxHealth` · `AttackDamage` · `MoveSpeed` · `BulletSpeed` · `BulletSize` · `CritRate` · `CritDamage`

### `class StatBlock` (no Unity dependency)
`float GetBonus(StatType stat)` · `float GetMultiplier(StatType stat)` → `1 + bonus` ·
`void AddBonus(StatType stat, float percentBonus)` · `void Clear()` ·
`void CopyFrom(StatBlock other)`

---

## Combat (`Assets/Scripts/Combat`)

### `interface IDamageable`
`bool IsAlive { get; }` · `void TakeDamage(float amount)`

### `interface IDamageableWithInfo`
`void TakeDamage(DamageInfo damage)`

### `interface IProjectileBlocker`
Marker interface (no members): a damageable that absorbs the hit instead of letting a
piercing `Projectile` continue. `EnemyTanker` implements it.

### `enum DamageMode`
`Default` · `Critical`

### `readonly struct DamageInfo`
| Kind | Member |
| --- | --- |
| Constructors | `DamageInfo(float amount, DamageMode mode)` · `DamageInfo(float amount)` (→ Default) · `DamageInfo(float amount, DamageMode mode, float knockbackDistance, float knockbackDuration)` · `DamageInfo(float amount, DamageMode mode, Vector2 knockbackDirection, float knockbackDistance, float knockbackDuration)` |
| Properties | `float Amount { get; }` · `DamageMode Mode { get; }` · `bool IsCritical { get; }` · `Vector2 KnockbackDirection { get; }` · `float KnockbackDistance { get; }` · `float KnockbackDuration { get; }` · `bool HasKnockback { get; }` |

Knockback is optional, so all older constructors (and call sites) keep working with no
push. A zero direction means "away from the attacker"; negative distances/durations are
clamped to zero. `KnockbackDistance` is the reference slide at mass 1 — receivers may
divide it by their own mass or resistance. `KnockbackDuration` is the hit-stun window.

### `static class HitParticles`
Shared combat bursts. Five emitter objects (`[HitParticles]` for sparks, `[DeathSmoke]` for
death smoke, `[SoulEscape]` for the rising ghost, `[DashDust]` for dash dust, `[HealSparkles]`
for heal glints, each created on its first burst) are reused; `Emit` pushes per-particle
colour, position, direction and speed, so no GameObject or array is allocated per burst.
| Kind | Member |
| --- | --- |
| Static | `Burst(Vector3 position, Color color)` |
| Static | `SmokeBurst(Vector3 position)` — white puff using the `Resources/Particles/particle_smoke` sprite |
| Static | `SoulEscape(Vector3 position)` — one ghost particle using `Resources/Particles/particle_soul`; rises and fades |
| Static | `DashDust(Vector3 position, Vector2 direction)` — dust flies opposite `direction` |
| Static | `HealSparkles(Vector3 position, int count)` — rising green glints using the `Resources/Particles/particle_heal` sprite; one reads as an idle glint, a dozen as the absorb burst |
| Static | `HealTint(float time)` — shared heal tint: `#5FE002` → `#C4DBB4` ping-pong, one cycle per second |
| Constants | Sparks: `BurstCount=8` · speed 1.5–3.5 · lifetime 0.25 · size 0.12 (×0.7–1.2) · `gravityModifier=0.4` · sorting order 190 |
| Constants | Smoke: `SmokeCount=14` · speed 0.4–1.4 (biased up) · lifetime 0.9 (×0.7–1.1) · size 0.45 (×0.7–1.3) · white `(1, 1, 1, 0.9)` · `gravityModifier=-0.05` · texture `Particles/particle_smoke` · sorting order 189 |
| Constants | Soul: one particle · forward drift ±0.15 with upward speed 0.8 · lifetime 1.5 · size 2.1 · white · `gravityModifier=-0.15` (accelerates upward) · texture `Particles/particle_soul` · sorting order 189 |
| Constants | Dust: `DustCount=6` · speed 0.6–1.6 opposite the dash + 0.8 spread · lifetime 0.3 (×0.7–1.2) · size 0.32 (×0.7–1.2) · tan `(0.72, 0.69, 0.62, 0.8)` · `gravityModifier=-0.02` · sorting order 20 (below characters) |
| Constants | Heal: speed 0.6–1.8 (biased up) · lifetime 0.6 (×0.7–1.2) · size 0.18 (×0.7–1.3) · tint sampled from `HealTint(Time.time)` — `#5FE002` ↔ `#C4DBB4`, `HealColorCycle=1` cycle/s · `gravityModifier=-0.4` · texture `Particles/particle_heal` · spin ±360°/s with a random start angle · sorting order 191 |

Built at runtime with the `Universal Render Pipeline/2D/Sprite-Unlit-Default` shader
(falls back to `Sprites/Default`); a missing shader makes the bursts no-ops instead of
logging. The smoke, soul and heal emitters load their sprite textures through a shared
`Resources.Load<Sprite>` cache; only heal enables rotation over lifetime, so the glints
tumble as they rise. Each heal particle samples `HealTint(Time.time)` when it is emitted,
so consecutive glints are slightly different shades of the same ping-pong gradient
(`#5FE002` ↔ `#C4DBB4`, one cycle per second). The emitters are plain scene objects, so
they are rebuilt after a scene load; the `SubsystemRegistration` hook only clears the
cached references. `Burst` is called from `PlayerVisualState.Flash()` and
`EnemyBase.PlayHitFeedback()`; `SmokeBurst` and `SoulEscape` are called from
`EnemyBase.Die()` and a `TrainingDummy`'s death; `DashDust` is called from
`PlayerVisualState` at dash start and every `dashDustInterval` (0.06 s) while the dash lasts;
`HealSparkles` is called from `HealthPickup` for the idle glint and the collect burst.

### `static class KillEvents`
Global kill broadcast: `event Action<Vector3> EnemyKilled`, carrying the world position where
the target died. `RaiseEnemyKilled(Vector3 position)` is called from `EnemyBase.Die()` and
from a `TrainingDummy`'s death, so every killable target (including runtime-spawned ones)
reports the same kill. `PlayerStats` subscribes to spawn a `HealthPickup` with its
`healthPerKill` reward; the `SubsystemRegistration` hook clears stale subscribers.

### `class HealthPickup : MonoBehaviour`
Kill-reward drop created by `PlayerStats` through the static factory; no prefab or scene
wiring. The art is the `Resources/Particles/particle_heal` sprite, tinted green.
| Kind | Member |
| --- | --- |
| Static | `Spawn(Vector3 position, float healAmount, PlayerStats player)` — no-op when the amount is not positive or the player is missing |
| Constants | `MagnetRadius=4` · `MagnetSpeed=10` · `CollectRadius=0.55` · `Lifetime=20` · `BobHeight=0.12` · `BobSpeed=3` · `SparkleInterval=0.18` · `CollectSparkles=12` |

Bobs in place, homes into the player inside `MagnetRadius`, and on `CollectRadius` calls
`PlayerStats.Heal(healAmount)` (clamped to max), emits `HitParticles.HealSparkles` and
destroys itself. Pickups despawn after `Lifetime` or when the player dies; `Time.deltaTime`
freezes them while paused. The 187×138 sprite (140 PPU) is tinted every frame from
`HitParticles.HealTint(Time.time)` (alpha 0.95), scaled to 0.6 and depth-sorted two orders
below characters (`SpriteYSorter` base order 98), so it pulses in step with its sparkles.

---

## Enemies (`Assets/Scripts/Enemies`)

### `enum EnemyState`
`Idle` · `Standby` · `Attack` · `Dead`

### `class EnemyStatsSO : ScriptableObject` — `Roguelike/Enemy Stats`
| Kind | Member |
| --- | --- |
| Properties (read-only) | `float MaxHealth` · `float MoveSpeed` · `float RoamRadius` · `float RoamSpeedMultiplier` · `float RoamPause` · `float DetectionRadius` · `float DeaggroRadius` (defaults to `DetectionRadius × 1.6` when unset) · `float AlertBroadcastRadius` · `float AttackRange` · `float AttackDamage` · `float AttackCooldown` · `float Mass` · `float KnockbackResistance` |
| Static factory | `EnemyStatsSO CreateRuntime(float maxHealth, float moveSpeed, float detectionRadius, float deaggroRadius, float attackRange, float attackDamage, float attackCooldown, float mass, float knockbackResistance)` — runtime-created asset for spawned bosses (no roam, no alert broadcast) |
| Config | `maxHealth=30` · `moveSpeed=2.5` · `roamRadius=2.5` · `roamSpeedMultiplier=0.45` · `roamPause=0.8` · `detectionRadius=5.5` · `deaggroRadius=0` · `alertBroadcastRadius=6.5` · `attackRange=1.2` · `attackDamage=8` · `attackCooldown=1.2` · `mass=1` · `knockbackResistance=0.2` |

`OnValidate` clamps health ≥ 1, radii/damage ≥ 0, cooldown ≥ 0.05, mass ≥ 0.05,
`roamSpeedMultiplier` and `knockbackResistance` to 0..1.

`Mass` is copied onto the enemy's `Rigidbody2D` in `Awake`. Knockback impulses divide by
it (heavy archetypes travel less) and it governs enemy-vs-enemy collision shoving.
Steering forces are mass-compensated, so a heavy enemy is not sluggish.

### `abstract class EnemyBase : MonoBehaviour, IDamageable, IDamageableWithInfo`
Requires: `Rigidbody2D` (adds a runtime `CircleCollider2D` if the prefab has none).
| Kind | Member |
| --- | --- |
| Events | `Action<EnemyState> StateChanged` · `Action<EnemyBase, float, float> HealthChanged` (enemy, current, max) · `Action<EnemyBase> Died` |
| Properties | `EnemyStatsSO Stats { get; }` · `EnemyState State { get; }` · `EnemyVisualState VisualState { get; }` · `bool IsDead { get; }` · `bool IsAlive { get; }` · `bool IsKnockedBack { get; }` · `Vector2 HomePosition { get; }` · `float CurrentHealth { get; }` · `float MaxHealth { get; }` · `Transform Target { get; }` · `Rigidbody2D Body { get; }` |
| Public methods | `OnReceiveAlert(Transform alertTarget)` · `OnAlertIndicatorShown()` · `SetAlertIndicatorDuration(float seconds)` · `ApplyKnockback(Vector2 direction, float distance, float duration)` · `TakeDamage(float amount)` · `TakeDamage(DamageInfo damage)` · `SetStatsForRuntime(EnemyStatsSO runtimeStats)` — inject tuning from a runtime spawner before `Awake` |
| Protected helpers | `DealDamage(IDamageable target, float amount, Vector2 direction)` — damage + push scaled by `amount * 0.24` over 0.15 s · `SetStateColors(Color walk, Color attack, Color die)` — restyle the placeholder tint |
| Protected | `IDamageable TargetDamageable` · `bool HasTarget` · `bool IsAttackReady` · `bool IsAttacking` · `virtual float AttackWindUp` · `bool HitOnAnimationEvent` · `float DistanceToTarget` · `float CurrentDeaggroRadius` · `abstract PerformAttack()` · `virtual UpdateIdle/UpdateStandby/UpdateAttack()` · `virtual bool CanDetectTarget()` · `ChaseTarget(float)` · `SetMoveDirection(Vector2, float)` · `StopMoving()` · `ToTargetDirection()` · `FaceDirection(Vector2, float degreesPerSecond = 0)` · `GetFacingAngle(Vector2)` · `HasLineOfSight(Vector2 origin, Vector2 direction, float distance)` · `ConsumeAttackCooldown()` · `StartAttack()` · `SetVisualState(EnemyVisualState)` · `SetState(EnemyState)` · `EnterStandby()` · `EnterIdle()` · `ResolveTarget()` · `SetTarget(Transform)` · `IsTargetValid()` · `virtual Die()` · `virtual OnDrawGizmosSelected()` |
| Config | `stats` · `playerTarget` · `enemyLayerMask` · `obstacleLayerMask` · `visualRoot` · `rotateVisual=false` · `avoidanceLookAhead=1.2` · `avoidanceStrength=1` · `moveAcceleration=60` · `stopAcceleration=90` · `alertIndicatorDuration=0.3` (fallback; `EnemyAlertUI` overrides it with its pop duration) · `standbyHoldDuration=0.15` · `standbyTurnSpeed=720` · `aggroLeashBuffer=4` · `knockbackScale=1` · `attackWindUp=0.25` · `hitOnAnimationEvent=false` · `tintStateColors=true` · `walkColor` · `attackColor` · `dieColor` · `showHealthBar=true` · `showDamageText=true` · `damageTextOffset=(0,0.6,0)` · `deathDestroyDelay=0.35` · `hitFlashColor` · `hitFlashDuration=0.1` · `hitScale=1.2` · `hitScaleDuration=0.15` · `walkSquash=0.08` (0–0.5) · `walkSquashFrequency=6` · `idleBreath=0.02` (0–0.5) · `idleBreathFrequency=1.2` · `attackStretch=0.15` (0–0.5) · `attackStretchDuration=0.2` · `drawGizmos=true` |

Target rescans every 0.5 s. Alert broadcast uses a 32-entry non-alloc buffer and falls back
to all layers when `enemyLayerMask` is empty. The attack cooldown floor is 0.05 s.

**Attack wind-up and visual states** — `StartAttack()` consumes the cooldown and runs the
shared `attackWindUp` while movement is locked (`IsAttacking`). `PerformAttack` then runs
and the state returns to Walk. With `rotateVisual=false` (default) the visual never spins;
it only flips X toward the target, and `GetFacingAngle` returns 0 so ranged enemies can fire.
The flip is skipped while `|direction.x| ≤ 0.15`, so a near-vertical approach keeps the last
facing instead of flickering left and right.
`VisualState` (Idle/Walk/Attack/Die) drives the `EnemySpriteAnimator` found on the enemy or
its `Visual` child; otherwise it tints the sprite (`walkColor`, `attackColor`, `dieColor`)
as a placeholder.
`hitOnAnimationEvent` makes melee skip its automatic hit so an Animation Event can call
`EnemyMelee.AnimationDealDamage()` on the exact clip frame.

**Hit feedback** — every `TakeDamage` starts a `hitFlashDuration` (0.1 s) red blend
(`hitFlashColor`) that fades back to the state tint, plus a `hitScale` (1.2×) pop on the
`Visual` transform that returns over `hitScaleDuration` (0.15 s) on a sine curve. Animated
enemies (sprite flipbook) flash red over white; the tint is skipped only when
`tintStateColors=false`. The same per-frame scale write carries the squash & stretch:
Walk bobs at `walkSquash`/`walkSquashFrequency`, Idle breathes at
`idleBreath`/`idleBreathFrequency`, and the attack wind-up stretches vertically by
`attackStretch` for `attackStretchDuration`. The authored `Visual` scale is the base, so
variant scales survive.

**Physics movement** — steering is velocity matching expressed as an acceleration-limited
`AddForce` (`moveAcceleration`, `stopAcceleration`), so external momentum from impulses and
enemy collisions is preserved and blended out instead of being overwritten. `StopMoving()`
only clears the steering target; the body brakes at `stopAcceleration`. `Awake` sets
`body.mass` from `EnemyStatsSO.Mass`, `linearDamping` 0 and gravity 0. `CircleCast2D` wall
steering keeps the last slide side when the approach is head-on (dot near zero), so the
enemy cannot alternate sides and stutter left/right against a wall. The visual renderer gets
a `SpriteYSorter` (`CharacterBaseOrder`) so enemies overlap the player by Y.

**Knockback** — `ApplyKnockback` adds a real `ForceMode2D.Impulse`, then sets
`linearDamping = 1 / duration` for the stagger window. Steering is suspended while
`IsKnockedBack`, so the body coasts under the engine's damping, collides normally and then
regains control. Effective slide ≈
`distance × knockbackScale × (1 − resistance) / mass` (distance is defined at mass 1).

`CurrentDeaggroRadius` is the runtime chase leash: it starts at
`EnemyStatsSO.DeaggroRadius` and is pinned to `hitDistance + aggroLeashBuffer` when the
enemy takes damage or receives a neighbour alert. That is what lets a shot from outside
detection range wake and commit the enemy without making it chase forever; `EnterIdle`
clears the override.

### `class EnemyMelee : EnemyBase`
| Kind | Member |
| --- | --- |
| Methods | `AnimationDealDamage()` — call from an attack-clip Animation Event |
| Config | Sounds are library names: `AttackSound` = `Melee_Attack`, `HitSound` = `Melee_Hit`, `DeathSound` = `Melee_Die` |

`EnemyMelee` also uses the shared `attackWindUp` from `EnemyBase` (0.25 s default; the shipped
Dog variant uses 0.66 s so its 8-frame attack clip at 12 fps ends on the hit frame) and
locks movement while it runs. Tick `hitOnAnimationEvent` to skip the automatic hit so the
Animation Event lands it on the exact frame.

### `class EnemyTanker : EnemyMelee, IProjectileBlocker`
| Kind | Member |
| --- | --- |
| Config | `windUpDuration=0.7` · `slamRadius=2.2` · `knockbackDistance=2.5` · `knockbackDuration=0.18` · `windUpTurnSpeed=540` · `slamTargetMask` · sounds are `Tank_*` names (slam uses `AttackSound`) |

Slam queries every layer and always accepts the player collider; `slamTargetMask` only
filters other damageables. Colliders are de-duplicated per damageable and `EnemyBase`
allies are always skipped. Knockback
prefers `PlayerTopDownMovement.ApplyKnockback`, then a dynamic `Rigidbody2D` impulse.
The tanker blocks piercing shots: a bullet still damages it but always stops there.
Its `EnemySpriteAnimator` plays the Beetle idle/walk loops and an 8-frame attack clip at 12 fps
that holds the last frame for the rest of the 0.7 s telegraph.

### `class EnemyRanged : EnemyBase`
| Kind | Member |
| --- | --- |
| Config | `projectilePrefab` · `firePoint` (auto-finds a direct `FirePoint`, then `Visual/FirePoint`, then self) · `rotationSpeed=540` · `projectileSpeed=9` · `projectileSpeedMultiplier=3` · `projectileLifetime=4` · `aimToleranceDegrees=8` · `projectileHitMask` · sounds are `Range_*` names (fire uses `AttackSound`) |

### `class BossEnemy : EnemyBase`
Ranged-only final boss. Holds `preferredRange`, backs off when crowded, orbits the player and
fires projectiles; movement is not locked while a shot is in flight. Spawned at runtime
by `BossEncounter` with `EnemyStatsSO.CreateRuntime(...)`; its shots are runtime-built
`EnemyProjectile`s, so the shared shooter/allied-enemy exclusions apply.
The FSM stays in `Idle` until `BeginFight(...)` + delay. During the fight it cycles
`attackPhaseDuration` of orbiting/firing and `restDuration` of standing still on the idle
clip; movement is deliberately simple (straight in, straight out, or one steady orbit) and the
orbit flips only every `strafeFlipInterval`. At the start of each idle breather it summons
1..`summonsPerRest` random prefab minions (melee / ranged / tanker) up to `maxLiveMinions` live,
loaded through `BossMinionCatalog`.
Its visual is the Turtle pirate flipbook (`Resources/Boss/BossVisual.prefab`: idle 4 / walk 8 /
attack 8 frames at 12 fps), so states come from the clips and only the hit flash tints the
sprite; the purple state colours are placeholders that never show while the art is present.
| Kind | Member |
| --- | --- |
| Static | `Sprite SolidSprite { get; }` — shared 1-unit white sprite, used as the missing-art fallback |
| Properties | `bool IsResting { get; }` — true during the idle breather |
| Methods | `Configure(EnemyStatsSO runtimeStats)` — call while the object is inactive, before `Awake` · `BeginFight(float delay = 0)` — leaves `Idle` after `delay` seconds |
| Protected | `CanDetectTarget()` (false until the fight starts) · `AttackWindUp = 0.12` · `PerformAttack()` · `UpdateAttack()` · `OnDisable()` |
| Config | `preferredRange=6` · `rangeTolerance=1.2` · `strafeSpeedMultiplier=0.75` · `strafeFlipInterval=6` · `attackPhaseDuration=4.5` · `restDuration=1.4` · `summonsPerRest=2` · `maxLiveMinions=3` · `summonRadius=2.5` · `shotSpeed=10` · `shotLifetime=4` · `shotSize=0.48` · `muzzleOffset=1.9` · `aimToleranceDegrees=12` |

### `class BossMinionCatalog : ScriptableObject` — `Roguelike/Boss Minion Catalog`
Asset at `Assets/Resources/Boss/BossMinionCatalog.asset`; loaded by
`Resources.Load<BossMinionCatalog>("Boss/BossMinionCatalog")`.
| Kind | Member |
| --- | --- |
| Static | `string ResourcePath = "Boss/BossMinionCatalog"` |
| Properties | `bool HasPrefabs { get; }` |
| Methods | `EnemyBase GetRandomPrefab()` — random entry from `minionPrefabs` (null when empty) |
| Config | `minionPrefabs` — the shipped `EnemyMelee` / `EnemyRanged` / `EnemyTanker` prefabs' `EnemyBase` components (serialized component references keep the prefab assets outside Resources) |

`BossEnemy` instantiates the chosen prefab at a ring position around itself, so the summoned
enemies keep their authored art, stats, alert UI, projectile prefab and health bars.

### `static class EnemyShots`
| Kind | Member |
| --- | --- |
| Static | `Sprite SolidSprite { get; }` — shared 1-unit white square for the runtime boss · `Sprite ShotSprite { get; }` — `Resources/Boss/BossProjectile.png` sprite, falls back to `SolidSprite` · `EnemyProjectile Spawn(float damage, Vector2 origin, Vector2 direction, float speed, float size, float lifetime, GameObject owner)` — builds a trigger bullet with the standard owner/allied-enemy filtering |

Used by `BossEnemy` (which has no authored projectile prefab); prefab minions keep their own
`EnemyProjectile` prefab.

### `class EnemySpriteAnimator : MonoBehaviour`
Optional flipbook player for archetypes that have art (Dog on `EnemyMelee`, Rabbit on
`EnemyRanged`, Beetle on `EnemyTanker`, Turtle on the boss's `Visual`). `EnemyBase.SetVisualState`
routes every state change to it and keeps the renderer white (only the hit flash tints it).
| Kind | Member |
| --- | --- |
| Methods | `Play(EnemyVisualState state)` — called by `EnemyBase`; `Attack` plays once and holds its last frame, `Die` freezes on the current frame (there is no death art) |
| Properties | `bool HasClips { get; }` — true when at least one frame array is assigned |
| Config | `idleFrames` · `walkFrames` · `attackFrames` · `framesPerSecond=12` · `walkSpeedThreshold=0.15` · `targetRenderer` (auto-finds the first child `SpriteRenderer`) |

Idle/walk are chosen from `Rigidbody2D.linearVelocity`, so roaming (which stays in
`EnemyState.Idle`) still plays the walk clip. An empty frame array is ignored; with no
animator or no frames the enemy keeps the tint placeholder. The component normally sits on
the enemy root; when it sits on the `Visual` child (the boss) it falls back to the parent
`Rigidbody2D` and `EnemyBase` finds it with `GetComponentInChildren`.

### `class EnemyProjectile : MonoBehaviour`
Requires: `Rigidbody2D` (adds a trigger `CircleCollider2D` if missing).
| Kind | Member |
| --- | --- |
| Methods | `Initialize(float amount, Vector2 direction, float speed, float lifetime, GameObject shooter, LayerMask layers)` - `layers = 0` keeps the prefab's serialized `hitMask`; impact pushes the target by `damage * 0.24` over 0.15 s along the bullet's travel direction |
| Config | `defaultLifetime=4` · `wallFadeTime=5` · `hitMask` · `impactEffect` · `rotateToDirection=true` |

A wall (aligned with `hitMask`) ends the bullet without removing it: it snaps flush to the
`CircleCast` centroid, stops the body/collider and fades its `SpriteRenderer`s out over
`wallFadeTime`. Hitting a damageable target still destroys it on the spot, and the lifetime
is a countdown while flying so a stuck bullet is never cut short.

### `class EnemyAlertUI : MonoBehaviour`
| Kind | Member |
| --- | --- |
| Config | `enemy` (auto-finds parent) · `canvasGroup` · `iconRoot` · `iconText` (all auto-created) · `alertGlyph="!"` · `alertColor=(1,0.35,0.1,1)` · `fontSize=72` · `sortingOrder=210` · `worldOffset=(0,0.9,0)` · `faceCamera=true` · `popDuration=0.18` · `popScale=1.35` · `displayDuration=1.5` (0 = stay while aware) · `hideWhenAttacking=false` · `fadeDuration=0.2` |

Shows once per `Idle → Standby` edge and never on `Attack`. `OnEnable` reports
`popDuration` to the enemy via `SetAlertIndicatorDuration`; the completed pop calls
`OnAlertIndicatorShown`, which releases the enemy's standby hold.

---

## Player (`Assets/Scripts/Player`)

### `class PlayerInputReader : MonoBehaviour` — `[DefaultExecutionOrder(-100)]`
Properties (all read-only): `Vector2 Move` · `bool JumpPressed` · `bool JumpHeld` ·
`Vector2 MouseScreenPosition` · `bool AttackPressed` · `bool AttackHeld` · `bool AttackReleased`

### `class PlayerStats : MonoBehaviour, IDamageable, IDamageableWithInfo`
| Kind | Member |
| --- | --- |
| Events | `Action OnStatsUpdated` · `Action<float, float> OnHealthChanged` (current, max) · `Action OnPlayerDied` · `Action OnShieldBlocked` |
| Properties | `float CurrentHealth { get; }` · `bool IsDead { get; }` · `bool IsAlive { get; }` · `int ShieldCharges { get; }` · `int MultiShotCount { get; }` |
| Methods | `ApplyUpgrade(UpgradeData)` (Stat category only; MaxHealth also heals the gain; saved to `RunState`) · `TakeDamage(float)` · `TakeDamage(DamageInfo)` (applies the payload's knockback through `PlayerTopDownMovement`, then `PlayerVisualState.Flash()`) · `Heal(float)` · `ResetHealth()` · `TrySpendHealth(float)` (attack cost; bypasses i-frames/shields, refuses a cost that would reach 0 HP) · `SetShieldCharges(int)` · `SetMultiShotCount(int)` |
| Stat getters | `GetMaxHealth()` · `GetAttackDamage()` · `GetMoveSpeed()` · `GetBulletSpeed()` · `GetBulletSize()` · `GetCritChance()` (clamped 0..1) · `GetCritDamage()` — `base × (1 + Σ bonuses)`, except `GetCritChance()` = `base + Σ bonuses` (flat) |
| Config | `baseMaxHealth=100` · `baseAttackDamage=10` · `baseMoveSpeed=6` · `baseBulletSpeed=12` · `baseBulletSize=1` · `baseCritRate=0.10` · `baseCritDamage=1.5` · `invulnerabilityDuration=0.5` · `regenAmount=1` · `regenInterval=5` · `healthPerKill=10` · `deathSFX` (hit plays `Player_Hit`) |

`OnEnable` subscribes to `KillEvents.EnemyKilled` and drops a `HealthPickup` carrying
`healthPerKill` (10 HP, clamped to max by `Heal` when absorbed) at the death position for
every kill, training dummies included.

### `class PlayerTopDownMovement : MonoBehaviour`
Requires: `Rigidbody2D`, `PlayerInputReader`, `PlayerStats`.
| Kind | Member |
| --- | --- |
| Properties | `Vector2 AimDirection { get; }` · `SpriteRenderer CharacterSprite { get; }` · `bool IsDashing { get; }` · `Vector2 DashDirection { get; }` |
| Methods | `SetChargeSpeedMultiplier(float)` · `ApplyKnockback(Vector2 direction, float distance, float duration)` · `Dash(Vector2 direction, float distance, float duration)` |
| Config | `characterSprite` · `aimPivot` · `flipSpriteTowardMouse = true` |

`Awake` attaches a `SpriteYSorter` to the body sprite (`CharacterBaseOrder`) and to the gun
under `aimPivot` (`CharacterBaseOrder + 1`), both anchored to the player root, so the
player/enemy sprites overlap by Y instead of a fixed order.

### `enum ChargeTier`
`None` · `Low` · `Medium` · `High`

### `class PlayerChargeShooter : MonoBehaviour`
Requires: `PlayerStats`, `PlayerTopDownMovement`, `PlayerInputReader`.
| Kind | Member |
| --- | --- |
| Events | `Action<ChargeTier, float> OnChargeProgress` (tier, 0..1 progress) · `Action OnFired` · `Action<int, int> OnAmmoChanged` (current, magazine) |
| Properties | `ChargeTier CurrentTier { get; }` · `bool IsCharging { get; }` · `float ChargeProgress { get; }` · `int Ammo { get; }` · `int MagazineSize { get; }` · `bool IsReloading { get; }` · `float ReloadProgress { get; }` |
| Config | `firePoint` · `projectilePrefab` · `multiShotSpread=12°` (fire plays `Player_Attack`) · `mediumTierTime=0.5` · `highTierTime=1.2` · `damageMultipliers={1, 1.5, 2.5}` · `bulletSpeedMultipliers={1, 1.3, 1.8}` · `playerMoveSpeedMultipliers={1, 0.7, 0.4}` · `knockbackDistances={0.25, 0.55, 1.0}` · `knockbackDuration=0.12` · `enemyKnockbackDistances={0.25, 0.7, 1.4}` · `enemyKnockbackDuration=0.14` · `quillHealthCost=0` · `magazineSize=1` · `reloadDuration=2` · `reloadMoveSpeedMultiplier=0.5` |

### `class Projectile : MonoBehaviour`
Requires: `Rigidbody2D`, `Collider2D` (trigger).
| Kind | Member |
| --- | --- |
| Properties | `float Damage { get; }` · `bool IsCritical { get; }` · `float KnockbackDistance { get; }` · `float KnockbackDuration { get; }` |
| Methods | `Initialize(float finalDamage, float finalSpeed, float scaleMultiplier, bool isCritical = false)` · `Initialize(float finalDamage, float finalSpeed, float scaleMultiplier, bool isCritical, float knockbackDistance, float knockbackDuration, int maxHits = 1)` — `maxHits` 1 stops on the first enemy, higher values pierce; the first enemy takes full `Damage`, each pierce takes half (`PierceDamageMultiplier` 0.5) |
| Config | `lifeTime = 3` · `wallFadeTime = 5` |

`FixedUpdate` sweeps a `CircleCast` across the distance travelled since the last physics
step, so high bullet speeds cannot tunnel through enemies; the trigger callback remains as a
fallback and duplicates are ignored.

The impact direction comes from the bullet's velocity (falling back to `transform.right`),
so the push always follows the shot. Targets that only implement `IDamageable` receive the
damage without knockback. A target implementing `IProjectileBlocker` (the `EnemyTanker`)
takes the hit and ends the shot even when pierces remain.

Walls do not delete the bullet: it snaps flush to the impact point, stops (body disabled)
and fades its `SpriteRenderer`s out over `wallFadeTime` (5 s), then destroys itself. The
lifetime is a countdown while flying, so the fade always plays out in full.

### `enum PlayerAnimState`
`Idle` · `Walk` · `Charge` · `Attack` · `Reload`

### `class PlayerVisualState : MonoBehaviour`
Added at runtime by `PlayerStats` when the prefab lacks one. Sprite flipbook for the
player's animation states: `PlayerAnimState Current { get; }`, `bool HasClips { get; }`.
Priority: Attack (extended to the attack clip's length after `OnFired`) > Reload > Charge >
Walk > Idle. Attack plays once and holds its last frame; Reload and Charge loop their own
clips whenever assigned (both fall back to the locomotion clip when empty).
Config: `idleFrames` · `walkFrames` · `chargeFrames` · `attackFrames` · `reloadFrames` ·
`framesPerSecond=10` · `chargeFramesPerSecond=4` · `reloadFramesPerSecond=3`
· `walkColor` · `chargeColor` · `attackColor` · `reloadColor` · `deadColor` (colors only apply
when the matching clip is empty) · `attackFlashDuration=0.12` · `hitColor` ·
`hitFlashDuration=0.1` · `hitScale=1.12` · `hitScaleDuration=0.15` · `walkSquash=0.08`
(0–0.5) · `walkSquashFrequency=8` · `idleBreath=0.02` (0–0.5) · `idleBreathFrequency=1.5`
· `dashStretch=0.35` (0–1) · `dashDustInterval=0.06`.

`Flash()` (called by `PlayerStats.TakeDamage`) blends `hitColor` over the current clip for
`hitFlashDuration` and pops the sprite scale to `hitScale` and back on a sine curve. The
scale is applied to the body sprite's transform, restored to its authored value afterwards.

`UpdateScale` composes all procedural scaling into that one write, so the hit pop does not
fight the animation: Walk bobs between `1 ± walkSquash` at `walkSquashFrequency`, Idle
breathes at `idleBreath`/`idleBreathFrequency`, and a dash stretches along its dominant
axes by `dashStretch` while squeezing the other axis. `UpdateDashDust` fires
`HitParticles.DashDust` at the sprite's feet on dash start and every `dashDustInterval`.

### `class AimCameraTarget : MonoBehaviour` — `[DefaultExecutionOrder(10)]`
Moves the transform a Cinemachine camera follows: stays on the player and leads toward the
cursor by a bounded, smoothed screen-space offset. Requires no Cinemachine reference itself.
| Kind | Member |
| --- | --- |
| Properties | `Vector2 LookAheadOffset { get; }` |
| Config | `player` · `input` · `aimCamera` (all auto-resolved) · `lookAheadStrength=0.35` (0–0.75) · `maxLookAhead=3` · `deadZoneRadius=0.5` · `smoothingTime=0.18` · `snapOnStart=true` |

### `class PlayerMovement : MonoBehaviour` — *(legacy platformer)*
Requires: `Rigidbody2D`, `PlayerInputReader`. Acceleration-based horizontal movement,
coyote time + jump buffering, overlap-circle ground check (gizmo-drawn).
Config: `moveSpeed=7` · `acceleration=70` · `jumpForce=12` · `groundCheck` ·
`groundCheckRadius=0.16` · `groundLayer` · `coyoteTime=0.1` · `jumpBufferTime=0.12` · `flipSprite=true`

### `class PlayerHealth : MonoBehaviour` — *(legacy platformer)*
| Kind | Member |
| --- | --- |
| Events | `static event Action<int, int> OnHealthChanged` · `static event Action OnPlayerDied` |
| Properties | `int CurrentHealth { get; }` · `int MaxHealth { get; }` · `bool IsDead { get; }` |
| Methods | `TakeDamage(int)` · `Heal(int)` · `ResetHealth()` |
| Config | `maxHealth=3` · `invulnerabilityDuration=0.6` · `deathSFX` (hit plays `Player_Hit`) |

---

## Skills (`Assets/Scripts/Skills`)

### `enum SkillType`
`Dash` · `BubbleShield` · `MultiShot`

### `readonly struct SkillDefinition`
Fields (all readonly): `Type` · `Name` · `Description` · `MaxLevel` · `Cooldown` ·
`CooldownReductionPerLevel` · `Duration` · `DurationBonusPerLevel` · `BaseValue` · `ValuePerLevel`
Static: `SkillDefinition Get(SkillType type)` — the spec values for the three skills.

### `class SkillData : ScriptableObject` — `Roguelike/Skill Data`
Fields: `skillName` · `description` · `icon` · `type` · `maxLevel=3` · `baseCooldown=10` ·
`cooldownReductionPerLevel=0` (0..0.75) · `baseDuration=0` · `durationBonusPerLevel=0` (0..1) ·
`baseValue=0` · `valuePerLevel=0`
Methods: `ClampLevel(int)` · `GetCooldown(int level)` · `GetDuration(int level)` ·
`GetValue(int level)` · `GetIntValue(int level)`

### `static class SkillMath` (no Unity dependency)
`ClampLevel(int level, int maxLevel)` · `Steps(int level, int maxLevel)` → level−1 ·
`Cooldown(base, reductionPerLevel, level, maxLevel)` (min 0.1) ·
`Duration(base, bonusPerLevel, level, maxLevel)` · `Value(base, perLevel, level, maxLevel)` ·
`IntValue(...)` (rounds away from zero)

### `static class SkillLibrary`
| Kind | Member |
| --- | --- |
| Constants | `ContentVersion = 2` |
| Methods | `SkillData Get(SkillType)` — Resources/Skills assets, else in-memory defaults · `SkillData Resolve(UpgradeData)` · `bool TryParseType(string id, out SkillType)` · `SkillData CreateDefault(SkillType)` · `ResetCache()` |

### `struct SkillBinding` — `[Serializable]`
Enums: `SkillBindingKind { None, Key, MouseButton, ScrollUp, ScrollDown }` ·
`SkillMouseButton { Right, Middle, Back, Forward }` (left stays reserved for shooting).
Fields: `kind` · `key` · `mouseButton`
Properties: `bool IsBound`
Static: `FromKey(Key)` · `FromMouseButton(SkillMouseButton)` · `FromScroll(bool up)`
Methods: `bool SameAs(SkillBinding)` · `bool WasPressedThisFrame()` — reads `Keyboard.current` /
`Mouse.current` (wheel delta ±0.01).

### `class SkillSlotState`
Fields: `SkillData Skill` · `int Level` · `float CooldownRemaining` · `float ActiveRemaining`
Properties: `bool IsEmpty` · `bool IsReady` · `bool IsActive`

### `class SkillSlotController : MonoBehaviour`
Requires: `PlayerStats`, `PlayerTopDownMovement`, `PlayerInputReader`.
| Kind | Member |
| --- | --- |
| Constants | `SlotCount = 3` · `ShieldSpritePath = "UI/ShieldBubble"` (`Resources`) |
| Methods | `SkillSlotState GetSlot(int)` · `SkillBinding GetSlotBinding(int)` · `SetSlotBinding(int, SkillBinding)` - swaps on collision, saved to `RunState` · `int IndexOfBinding(SkillBinding)` · `int FindSlot(SkillData)` · `bool IsOwned(SkillData)` · `int GetLevel(SkillData)` · `bool CanUpgrade(SkillData)` · `AssignSkill(int, SkillData)` - level 1, replaces, saved · `UpgradeSkill(SkillData)` - +1 clamped, saved · `ClearSlot(int)` · `bool TryActivate(int)` |
| Config | `slotBindings = {Digit1, Digit2, Digit3}` · `shieldColor = white @ 50% alpha` (tints the bubble sprite) · `shieldScale=1.5` |

---

## Upgrades (`Assets/Scripts/Upgrades`)

### `enum UpgradeCategory`
`Stat` · `Active`

### `class UpgradeData : ScriptableObject` — `Roguelike/Upgrade Data`
Fields: `upgradeName` · `description` · `icon` · `category` · `statType` ·
`percentBonus=0.10` (Crit Rate uses flat chance points, e.g. `0.05` = +5%) · `abilityID` · `skill`

### `readonly struct StatUpgradeDefinition`
Fields: `Stat` · `Name` · `Description` · `Bonus`
Static: `StatUpgradeDefinition[] All` — the seven supported stat upgrades.

### `static class UpgradeLibrary`
| Kind | Member |
| --- | --- |
| Constants | `ContentVersion = 2` |
| Methods | `List<UpgradeData> GetDefaults()` — `Resources/Upgrades` assets, else the in-memory 7 stats + 3 skills · `List<UpgradeData> GetPool(List<UpgradeData> serialized, int contentVersion)` — serialized pool only when version matches and entries are supported, else `GetDefaults()` · `Sprite GetSkillIcon(SkillData)` — the Active card's icon, `SkillData.icon` as fallback · `UpgradeData CreateStatUpgrade(string name, string desc, StatType, float percent)` · `UpgradeData CreateSkillUpgrade(SkillData)` · `ResetCache()` |

`CreateStatUpgrade`/`CreateSkillUpgrade` load the per-card sprite from
`Resources/UI/Skills/` (`Stat_{StatType}` for stats, `SkillData.icon` for skills) and
fall back to `Resources/UI/StatDamage` only when that sprite is missing.

---

## Demo (`Assets/Scripts/Demo`)

### `class TrainingDummy : MonoBehaviour, IDamageable, IDamageableWithInfo`
Requires: `Collider2D`. Prefab: `Assets/Prefabs/Targets/TrainingDummy.prefab` (sprite +
`BoxCollider2D` + component).
| Kind | Member |
| --- | --- |
| Events | `Action<TrainingDummy, float, float> Damaged` (dummy, current, max) · `Action<TrainingDummy> Killed` |
| Properties | `float CurrentHealth { get; }` · `float MaxHealth { get; }` · `bool IsAlive { get; }` |
| Methods | `TakeDamage(float)` · `TakeDamage(DamageInfo)` |
| Config | `maxHealth=25` · `body` · `healthyColor` · `deadColor` · `showHealthBar=true` · `showDamageText=true` · `damageTextOffset=(0, 0.15, 0)` · `hitFlashColor` · `hitFlashDuration=0.1` · `hitScale=1.15` · `hitTiltAngle=12` · `hitAnimationDuration=0.15` |

On death it also raises `KillEvents.EnemyKilled` with its position, so killing a dummy drops
the player's `HealthPickup` kill reward like any enemy.

### `class StageController : MonoBehaviour`
Per-level flow. Auto-finds every `TrainingDummy` and `EnemyBase` in the scene once at
`Start`, opens the reward screen when the last one dies, then unlocks `exitZone` after
`StageUpgradeUI.OnUpgradeApplied` fires.
`ForceWinStage()` — opens the upgrade screen immediately (debug button).
Property: `RewardOnClear { get; set; } = true` — set `false` on final-boss levels so a clear
unlocks the exit without opening the draft (`BossEncounter` does this at runtime).
Config: `upgradeUI` (auto-found) · `exitZone` (auto-found, inactive at scene load).

### `class BossEncounter : MonoBehaviour`
Final-boss flow for `Level_10`. Auto-created on scene load by a
`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` hook that also listens to
`SceneManager.sceneLoaded`, so direct Play and normal loads both work.
`Start` spawns the runtime boss (`THE WARDEN`), disables `StageController.RewardOnClear`,
plays the intro, then returns control. The intro pans/zooms the Cinemachine rig to a
close-up of the boss (lens `closeUpOrthographicSize` 3.2) and letterboxes a title card while
the player's movement/shooter/skills are disabled; afterwards the camera pulls back and the
boss stays idle for `postCutsceneIdleSeconds` (1.2) before `BeginFight()`. The screens are
authored prefabs loaded from `Resources/Boss/`: `BossIntro.prefab` (letterbox, shade and
title text, faded through its root `CanvasGroup`), `BossHealthBar.prefab` (1000×64 top-centre
HUD bar whose `Fill` image and `BossHealthValue` text are bound by child name and driven from
`EnemyBase.HealthChanged`) and `BossVictory.prefab` (fills `StatsBody` / `SkillsBody` /
`Score`; its **MAIN MENU** button uses the prefab's own `GameFlowUI.LoadMainMenu`). On
`EnemyBase.Died` it adds 1000 score, raises `GameManager.TriggerVictory()`, freezes time and
shows the victory prefab. Missing prefabs log an error and skip that screen.
Constants: `BossSceneName="Level_10"` · `BossDisplayName="THE WARDEN"` ·
`BossTitle="GUARDIAN OF PUSPUS"` (the title-card text itself is serialized in
`BossIntro.prefab`).
Boss tuning (runtime `EnemyStatsSO`): health 500 · speed 3.4 · detection 30 · deaggro 70 ·
range 8.5 · damage 6 · cooldown 0.55 · mass 3 · knockback resistance 0.45. The visual is the
Turtle pirate prefab at `Resources/Boss/BossVisual.prefab`, instantiated at 1.2× scale (loaded
by `Resources.Load`, with the white-square fallback if it is missing). The boss summons
random melee / ranged / tanker minions during its idle breathers (see `BossEnemy`).

### `class LevelBootstrap : MonoBehaviour`
Promotes `MainMenu → Playing` on direct Play. Config: `promoteToPlayingOnDirectPlay = true`.

### `class DamageOnTouch : MonoBehaviour`
Requires: `Collider2D`. Ticks damage to `PlayerHealth`, falling back to `PlayerStats`.
Config: `damage=1` · `tickInterval=0.8`.

### `class GoalZone : MonoBehaviour`
Requires: `Collider2D`. Level exit. Fires when a `PlayerStats` (top-down player) or
`PlayerHealth` (platformer demo) enters: loads `nextSceneName`, or fires
`GameManager.TriggerVictory()` when the name is empty.
While active and off-screen it shows a HUD arrow (runtime `Image` on the shared canvas)
pointing at the exit, pulsing up/down; it hides when the exit is on screen, the game is
paused, or the zone has fired.
Config: `nextSceneName` (empty = end of run) · `onlyOnce = true` · `arrowSprite` (drawn
pointing up; empty = generated triangle placeholder) · `arrowColor = (0.35, 1, 0.45, 1)` ·
`arrowSize = 96` · `arrowPulseSpeed = 4` · `arrowPulseAmount = 0.15`.

### `class DemoDebugButtons : MonoBehaviour`
`DamagePlayer(int)` · `AddScore(int)` · `TriggerVictory()` · `TriggerGameOver()`

---

## UI (`Assets/Scripts/UI`)

### `class SceneUIManager : MonoBehaviour`
Config: `hudPanel` · `pausePanel` · `gameOverPanel` · `victoryPanel` · `scoreText` · `scoreFormat="Score: {0}"`. Toggles panels from `GameManager` events.

### `class GameFlowUI : MonoBehaviour`
`StartNewGame()` · `RestartLevel()` · `RestartRun()` · `ResumeGame()` · `PauseGame()` ·
`LoadMainMenu()` · `LoadScene(string)` · `QuitGame()`
Config: `firstLevelSceneName="Level_00"` · `restartSceneName="Level_00"` · `mainMenuSceneName="MainMenu"`.
`RestartRun()` calls `GameManager.StartNewGame(restartSceneName)`, so `RunState` and the score reset.

### `class OptionsUI : MonoBehaviour`
`Refresh()` · `Show()` · `Hide()` · `TogglePanel()`
Uses the skill keybind rows authored under `keybindContainer` (`Slot_1..3` + `Key_1..3`) when
present, otherwise builds three rows at runtime; clicking a binding listens for the next key,
mouse button or wheel direction and locks `GameManager.PauseInputEnabled` until assigned or `Esc`.
Config: `masterSlider` · `bgmSlider` · `sfxSlider` · `masterMuteToggle` · `bgmMuteToggle` ·
`sfxMuteToggle` · `fullscreenToggle` · `panelRoot` · `keybindContainer`.

### `class PauseMenuUI : MonoBehaviour`
`ShowRestartConfirm()` · `CancelRestart()`. `OnEnable` hides the options page and confirm
dialog. Config: `confirmPanel` · `optionsUI`.

### `class PlayerStatsUI : MonoBehaviour`
Config: `playerStats` (auto-found) · `healthText` · `healthFill` · `healthFormat="HP: {0:0}/{1:0}"`.

### `class PlayerHealthUI : MonoBehaviour` — *(legacy)*
Config: `playerHealth` · `healthText` · `healthFill` · `healthFormat="HP: {0}/{1}"`.

### `class StatsDebugUI : MonoBehaviour`
Config: `stats` (auto-found) · `statsText` (right-hand values) · `labelsText` (left-hand labels, set to the fixed six-stat list). Refreshes on `stats.OnStatsUpdated` and in `Start`, so `RunState` bonuses applied by the player's later `Awake` still show on level load.

### `class ChargeBarUI : MonoBehaviour`
Config: `shooter` (auto-found) · `fill` · `fadeDuration=0.35`.

### `class ReloadBarUI : MonoBehaviour`
Config: `shooter` (auto-found) · `fill` · `fadeDuration=0.35`. Polls `shooter.IsReloading` / `shooter.ReloadProgress` every frame (no event); fill amount = progress (min 0.02 while reloading, 0 when ready), bar root fades in/out via a `CanvasGroup` added at runtime when missing.

### `class UpgradeCardUI : MonoBehaviour`
`Setup(UpgradeData data, string categoryLabel, string description, Action<UpgradeData> onSelectedCallback)`
Config: `titleText` · `categoryText` · `descriptionText` · `iconImage` · `button`.

### `class UIButtonJuice : MonoBehaviour`
Requires: `Button`. Implements the pointer handlers; the button springs between three
scale targets — idle `(1, 1)`, hover `(hoverScale + hoverStretch, hoverScale - hoverStretch)`,
press `(1 + pressStretch, pressSquash)` — and the spring overshoots so a click squashes and
pops back. Runs on unscaled time, so paused menus still animate.
Static: `Attach(Button)` — adds the component once · `AttachAll()` — adds it to every
`Button` in the loaded scenes, inactive panels included. `AttachAll()` runs once after the
first scene load and again on every `SceneManager.sceneLoaded`; `SkillUIUtility.CreateButton`
calls `Attach` for runtime-built buttons.
Config: `hoverScale=1.06` · `hoverStretch=0.04` · `pressStretch=0.14` · `pressSquash=0.85` ·
`stiffness=260` · `damping=14`.

### `class StageUpgradeUI : MonoBehaviour`
| Kind | Member |
| --- | --- |
| Events | `Action<UpgradeData> OnUpgradeApplied` |
| Properties | `bool IsOpen { get; }` |
| Methods | `OpenUpgradeScreen()` — pauses, drafts 3 cards · `CloseUpgradeScreen()` — restores time scale + pause input |
| Config | `playerStats` · `skillSlots` · `slotPicker` · `panelRoot` · `cardButtons` · `contentVersion` (0 = runtime defaults) · `upgradePool` |

### `class EnemyHealthBarUI : MonoBehaviour`
| Kind | Member |
| --- | --- |
| Properties | `float Opacity { get; }` · `bool IsHidden { get; }` · `float TimeSinceDamage { get; }` |
| Static | `EnemyHealthBarUI CreateWorldSpace(TrainingDummy target, Sprite fillSprite = null, TMP_FontAsset font = null)` · `EnemyHealthBarUI CreateWorldSpace(EnemyBase target, Sprite fillSprite = null, TMP_FontAsset font = null)` |
| Methods | `Bind(TrainingDummy)` · `Bind(EnemyBase)` · `SetHealth(float current, float max)` · `NotifyDamaged()` · `ApplyDamage(float current, float max)` · `Show()` · `HideImmediately()` |
| Config | `enemy` · `enemyBase` · `canvasGroup` · `healthFill` · `healthText` · `healthFormat="{0:0}/{1:0}"` · `hideDelay=3` · `fadeDuration=0.5` · `visibleAlpha=1` · `hiddenAlpha=0` · `startVisible=false` · `followEnemy=true` · `followTarget` · `followOffset=(0, 1.1, 0)` · `faceCamera=true` |

The canvas order is forced to 200 (above the character Y-sort band) for both
runtime-created and prefab-authored bars.

### `class DamageTextStyle` — `[Serializable]`
Fields: `fontSize=40` · `color=#D58D5A` · `fontStyle` · `lifetime=0.85` · `riseDistance=1.2` ·
`fadeStart=0.6` · `scaleCurve` · `shakeAmplitude=0` · `shakeFrequency=25` · `rotationAmplitude=0`

### `class FloatingDamageText : MonoBehaviour`
`Initialize(TMP_Text text, DamageTextStyle style, Vector3 worldPosition)` — rises, pops,
shakes, fades, self-destroys.

### `class FloatingDamageTextSystem : MonoBehaviour`
| Kind | Member |
| --- | --- |
| Static | `FloatingDamageTextSystem Instance { get; }` — finds or creates the system · `Spawn(Vector3, float amount, DamageMode)` · `Spawn(Vector3, DamageInfo)` |
| Config | `font` · `canvasScale=0.01` · `horizontalJitter=0.15` · `defaultStyle` · `criticalStyle` |

The runtime world-space canvas uses sorting order 300, above the health bars (200) and
alert icons (210).

### `class SkillBarUI : MonoBehaviour`
| Kind | Member |
| --- | --- |
| Config | `skillSlots` · `cardPrefab` (Assets/Prefabs/UI/SkillCard.prefab) · `outlineColor` · `frameColor` · `panelColor` · `emptyPanelColor` · `textColor` · `activeTint` |

Scene-authored HUD card bar (`SkillBar` under `HUD`): three 160×220 cards,
174 px apart, anchored at y=80. The card visual is `Assets/Prefabs/UI/SkillCard.prefab`;
`cardPrefab` spawns a missing `Slot_N` at runtime (the shipped HUD leaves the bar empty and
lets `Awake` spawn all three), and **Tools > Roguelike Kit > Create Skill Card Prefab** can
bake the instances into `HUD.prefab` for an in-editor preview. Edit that prefab to restyle
every card. `Update` retries the `SkillSlotController` lookup every 0.25 s until found, so the
bar still updates when `StageUpgradeUI` adds the controller after this bar's `Awake`. `Awake` binds
the child names `Icon`, `Glyph`, `Cooldown`, `Key`, `Name`, `Status`, `Panel`, `Badge`, `CrossA`
and `CrossB` recursively (the prefab nests the parts, e.g. `Icon` under `Panel`), hides
`KeyBacking`, and skins slots that predate the prefab (no `Panel` child) in code from
`SkillUIUtility` rounded sprites using the card colour fields. The level line reads `Level n`
(or `ACTIVE x.x s`), a vertical shade drains over the panel during cooldown, and empty slots
show a dark panel with `Empty` and a cross. Missing children are skipped instead of throwing.
The icon is `UpgradeLibrary.GetSkillIcon(skill)` — the skill's Active upgrade card sprite,
with `SkillData.icon` only as the fallback when no card exists.

### `class SkillSlotPickerUI : MonoBehaviour`
| Kind | Member |
| --- | --- |
| Properties | `bool IsOpen { get; }` · `bool HasPendingSkill { get; }` |
| Static | `SkillSlotPickerUI EnsureFor(SkillSlotController)` · `EnsureFor(SkillSlotController, Transform parent)` |
| Methods | `Initialize(SkillSlotController)` · `Open(SkillData, Action onChosen)` — equip mode · `OpenBindings()` · `OpenBindings(int slotToRebind)` — keybind mode (keyboard, mouse buttons or wheel) |

Full-screen equip/keybind modal. Binds the authored children of
`Assets/Prefabs/UI/SkillSlotPicker.prefab` by name (`Title`, `Subtitle`, `Slot_1..3`,
`Key_1..3`, `Back`); `EnsureFor` builds the same panel through `SkillUIUtility` only when
the hierarchy is missing. An authored instance starts inactive, so `BuildIfNeeded` falls
back to `gameObject` when `panelRoot` is unset before the first `Open`. In equip mode the
authored `PendingIcon` image shows the chosen skill; each slot row has an optional `Icon`
image filled from `UpgradeLibrary.GetSkillIcon` (hidden for empty slots or skills without
art).

### `static class SkillUIUtility`
`Sprite WhiteSprite { get; }` · `Sprite RoundedSprite(int radius)` — cached, 9-sliced,
anti-aliased white rounded rectangle (tint with `Image.color`; use `Image.Type.Sliced`) ·
`string KeyLabel(Key)` (e.g. `Digit1 → "1"`) ·
`string BindingLabel(SkillBinding, bool compact = false)` — keys, `RMB`/`MMB`/`M4`/`M5`,
`WHEEL UP` / `WHEEL DOWN` (compact `W↑` / `W↓`) ·
`BindingInputResult ReadBindingInput(out SkillBinding)` — scans keyboard, right/middle/extra
mouse buttons and the wheel; `Esc` → `Cancelled` ·
`Canvas GetOrCreateCanvas()` — prefers the overlay canvas that owns `HUD`, else the lowest
`sortingOrder` (skips the `[SYSTEMS]` fade canvas at 1000) · `EnsureEventSystem()` ·
`Image CreateImage(parent, name, anchor, position, size, color)` ·
`TextMeshProUGUI CreateText(parent, name, content, fontSize, color, alignment, anchor, position, size, bold = false)` ·
`Button CreateButton(parent, name, label, anchor, position, size, fontSize = 24)`

### `enum BindingInputResult`
`None` · `Captured` · `Cancelled`

---

## Editor (`Assets/Editor`)

### `internal static class JamStarterKitSetup`
Constants: `SystemsPrefabPath` · `MixerPath` · `MainMenuScenePath` · `LevelScenePath` · `PlayerPrefabPath`
Methods: `bool NeedsSetup()` · `SetupAll()` *[MenuItem: Tools/Jam Starter Kit/Setup Project]* ·
`WireMainMenuFromMenu()` *[Wire Main Menu Buttons]* · `SelectSystemsPrefab()` *[Select [SYSTEMS] Prefab]*

### `internal static class JamAutoSetup` — `[InitializeOnLoad]`
Runs `SetupAll()` once per editor session when generated assets are missing (skipped in
batch mode / while busy).

### `internal static class JamDemoSceneBuilder`
`Build(AudioMixer mixer)` — legacy platformer scene generator.

### `internal static class RoguelikeDemoBuilder`
Constants: `ScenePath` · `PlayerPrefabPath` · `ProjectilePrefabPath` · `UpgradesFolder`
Methods: `BuildFromMenu()` / `BuildAll()` *[Tools/Roguelike Kit/Build Level 01]* ·
`OpenTestScene()` *[Open Level 01]* · `AddEnemyHealthBarsToOpenScene()` *[Add Enemy Health Bars]* ·
`AddEnemyHealthBarsToLevel01()` (batch)

### `internal static class AimCameraSetup`
`InstallFromMenu()` *[Tools/Roguelike Kit/Install Aim Camera]* · `int EnsureRig(Transform player, Camera camera)`.
Adds a `CinemachineBrain` to the main camera, reuses or creates `Aim Camera Target`
(`AimCameraTarget`) and `CM Aim Camera` (`CinemachineCamera` + `CinemachinePositionComposer`),
and wires Follow. A fresh camera gets priority 10, an orthographic lens copied from the main
camera, and 0.25 follow damping; re-runs preserve tuned lens/damping/priority values.

### `public static class SkillSystemSetup`
`Install()` *[Tools/Roguelike Kit/Install Skill System]* — authors skill/upgrade assets,
adds `SkillSlotController` to the player prefab, stamps the pool + `ContentVersion` into Level_01.

### `public static class EnemyAISetup`
Constants: `StatsFolder = Assets/ScriptableObjects/Enemies` · `PrefabsFolder = Assets/Prefabs/Enemies` ·
`BasePrefabPath` · `MeleePrefabPath` · `RangedPrefabPath` · `TankerPrefabPath` · `ProjectilePrefabPath`.

| Kind | Member |
| --- | --- |
| Menu methods | `Install()` *[Tools/Roguelike Kit/Install Enemy AI]* · `ConfigureLevelLayers()` *[Tools/Roguelike Kit/Configure Enemy Layers In Level 01]* |
| Behavior | Reserves Player/Enemy/Obstacle layers at 8/9/10; creates missing stat assets and prefabs; preserves existing assets; sets the player prefab layer; optionally assigns Level_01 wall/player layers |

### `public static class LevelSceneOrganizer`
`OrganizeLevelScene()` *[Tools/Organize Level Scene]* — groups the open `Level_*` Hierarchy
by responsibility; one Undo step; repeatable.

### `public static class LevelUIPrefabSetup`
`ExtractUI()` *[Tools/Roguelike Kit/Extract UI Prefabs]* — creates
`Assets/Prefabs/UI/{HUD,PausePanel,GameOverPanel,UpgradePanel}.prefab`, adds a local
`GameFlowUI` to button-bearing panels, and replaces the Canvas panels in Level_00/Level_01
with prefab instances. Existing prefabs are reused; already-instanced panels are skipped.

### `public static class SkillCardPrefabSetup`
`Create()` *[Tools/Roguelike Kit/Create Skill Card Prefab]* — builds
`Assets/Prefabs/UI/SkillCard.prefab` from the legacy `HUD.prefab` `SkillBar/Slot_1` skin
(generated sprites swapped for the builtin `UISprite`), replaces `HUD.prefab`'s `Slot_1..3`
with prefab instances, and wires `SkillBarUI.cardPrefab` so scenes without the instances can
spawn cards. Existing prefab and instances are reused.

### `public static class AudioLibraryFolderImporter`
`Import()` *[Tools/Jam Starter Kit/Import Audio From Folder]* — picks a folder under `Assets`
and assigns each audio clip to the `AudioLibrarySO` entry with the same name. `Prefix 1-4`
fills `Prefix1`…`Prefix4`; `Enemy_X` fills `Melee_X`/`Range_X`/`Tank_X` when empty. Overwrites
the entry's clip; unmatched names are logged.

### `internal static class JamSetupUtils`
`EnsureFolder(string)` · `BeginWorkScene(out Scene, out bool)` / `EndWorkScene(Scene, Scene, bool)` ·
`SetObjectField` / `SetStringField` / `SetBoolField` / `SetFloatField` / `SetIntField` ·
`GetOrCreatePlaceholderSprite()` (`PlaceholderSpritePath = Assets/Art/PlaceholderSquare.png`) ·
`GetBuiltinUISprite(string)` · `CreateCanvas(string)` · `CreateContainer(Transform, string, bool)` ·
`CreatePanel(Transform, string, Color, bool)` · `Stretch(RectTransform)`
