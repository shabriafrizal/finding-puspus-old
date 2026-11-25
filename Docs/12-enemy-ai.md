# 12 — Enemy AI (Melee, Ranged, Tanker)

A modular, event-driven enemy AI kit for the **2D top-down** project. It keeps the
requested architecture — ScriptableObject stats, `IDamageable`, enum FSM, one-shot alert
broadcast, archetype subclasses, projectile, world-space alert UI and scene gizmos — while
using the project's actual physics stack:

| Requested 3D design | Implemented 2D version | Why |
| --- | --- | --- |
| `NavMeshAgent` pathfinding | `Rigidbody2D` forces + `CircleCast2D` steering | The game is 2D on the XY plane; a NavMesh (XZ) cannot path here. Physics colliders block walls. |
| `Physics.OverlapSphereNonAlloc` | `Physics2D.OverlapCircle` with `ContactFilter2D` + reused array | 2D colliders, same non-alloc pattern. |
| `Physics.Raycast` line of sight | `Physics2D.Raycast` | 2D walls. |
| Rotate on the Y axis | Flip the sprite on X (optional Z rotation via `rotateVisual`) | Keeps enemy art upright by default; 2D facing is a left/right mirror. |
| `Projectile.cs` | `EnemyProjectile.cs` | `Projectile` already exists for the player's gun in the global namespace. |

No Unity AI Navigation package is required, and **no NavMesh baking step exists** in this
2D setup.

Steering is local (`CircleCast2D` look-ahead), which is enough for the arena's convex
rooms and scattered walls. A maze with deep concave dead ends would need a real 2D
pathfinder on top; the state machine and attack hooks are independent of the movement
helpers, so that can be swapped without touching the archetypes.

Files: `Assets/Scripts/Enemies/` — `EnemyStatsSO`, `EnemyBase` (+ `EnemyState`),
`EnemyMelee`, `EnemyTanker`, `EnemyRanged`, `BossEnemy`, `BossMinionCatalog`,
`EnemyShots`, `EnemyProjectile`, `EnemyAlertUI`, `EnemySpriteAnimator`.

## Shipped assets

The authored assets are included in the project:

| Asset | Path |
| --- | --- |
| Base prefab | `Assets/Prefabs/Enemies/EnemyBase.prefab` |
| Melee / Ranged / Tanker variants | `Assets/Prefabs/Enemies/Enemy{Melee,Ranged,Tanker}.prefab` |
| Enemy bullet | `Assets/Prefabs/Enemies/EnemyProjectile.prefab` |
| Stat assets | `Assets/ScriptableObjects/Enemies/EnemyStats_{Melee,Ranged,Tanker}.asset` |

The prefabs are real **Prefab Variants** of `EnemyBase.prefab`, already wired with the
sample stat assets, `Enemy`/`Obstacle` masks, a ranged `FirePoint` and the alert UI canvas.
`RoguelikePlayer.prefab` may sit on either `Default` or the `Player` layer; masked attacks
(`EnemyProjectile`, the `EnemyTanker` slam) always accept the player collider, and the mask
only filters other colliders. Level_01's four walls are on `Obstacle`.

Run **Tools > Roguelike Kit > Install Enemy AI** to recreate any missing layer, stat asset
or prefab. Existing assets are left untouched so tuning survives re-runs. **Tools >
Roguelike Kit > Configure Enemy Layers In Level 01** re-applies the Player/Obstacle layers
to the scene.

## Sprite animation (Dog / Rabbit / Beetle / Turtle)

The art in `Assets/Art/Sprite/Enemy/` ships as sliced sprite sheets (Multiple sprite mode,
100 px per unit) and is wired as a flipbook on the matching variant:

| Variant | Art folder | Clips |
| --- | --- | --- |
| `EnemyMelee` | `Dog/` | `Idle_0–7` · `Walk_0–7` · `Attack_0–7` |
| `EnemyRanged` | `Rabbit/` | `Idle_0–7` · `Walk_0–7` · `Attack_0–7` |
| `EnemyTanker` | `Beetle/` | `Idle_0–3` · `Walk_0–7` · `Attack_0–7` |
| Boss visual (`Resources/Boss/BossVisual.prefab`) | `Turtle/` | `Idle_0–3` · `Walk_0–7` · `Attack_0–7` |

- `EnemySpriteAnimator` sits on the variant root (not on `Visual`) for the minions; the boss
  keeps its copy on the `Visual` child prefab and the animator reads the parent
  `Rigidbody2D`. `framesPerSecond` 12, `walkSpeedThreshold` 0.15. It auto-finds the child
  `SpriteRenderer` and resets its color to white, because the placeholder tint would
  otherwise multiply the art.
- `EnemyBase.SetVisualState` drives Idle/Walk/Attack/Die. Idle vs. walk is then refined by
  `Rigidbody2D` speed, so roaming (still `EnemyState.Idle`) plays the walk clip. Attack is
  one-shot and holds its last frame; there is no death art, so `Die` freezes the current
  frame until `deathDestroyDelay` removes the object.
- The art is 100 px per unit, so the minion variants scale `Visual` to `0.55` (about 1.3
  units tall next to the 1-unit player square). `FirePoint` sits at local `(1, 0, 0)` under
  `Visual`, which puts the muzzle at the front edge of the sprite. The tanker uses scale
  `0.68` (Beetle is close to the old tanker's on-screen size) so the tanker reads bigger than
  Dog/Rabbit. The boss visual uses scale `0.59` (its art is ~355×387 px) so the Warden
  reads bigger than a minion.
- Every shipped archetype now carries an `EnemySpriteAnimator`; only `EnemyBase.prefab`
  itself keeps the color-tint placeholder used by the installer.
- Hit feedback lives in `EnemyBase`, so every archetype (art or placeholder) flashes
  `hitFlashColor` for `hitFlashDuration` (0.1 s) and pops `Visual` to `hitScale` (1.2×) for
  `hitScaleDuration` (0.15 s) on every `TakeDamage`. The pop restores the captured
  `Visual` scale, so variant scales like `0.55`, `0.68` and `0.59` survive. The same per-frame
  write animates squash & stretch: Walk bobs (`walkSquash` 0.08 at 6 Hz), Idle breathes
  (`idleBreath` 0.02 at 1.2 Hz), and the attack wind-up stretches by `attackStretch` (0.15)
  over `attackStretchDuration` (0.2 s).

---

## State machine

The FSM is deliberately strict: three behaviour states plus `Dead`, and transitions are
edge-triggered. `StateChanged` (and therefore the "!" indicator) only fires when the state
actually changes.

```text
              player inside detectionRadius with clear line of sight
   Idle ────────────────────────────────────────────────────────► Standby
     ▲    roams inside roamRadius                                  │  stops, turns to face
     │                                                             │  "!" plays once, then
     │                                                             │  standbyHold elapses
     │                                                             ▼
     │                                                           Attack
     │                                                             │  chases while out of
     │      distance > DeaggroRadius (or the target is lost)        │  range, attacks inside
     └─────────────────────────────────────────────────────────────┘

   any state ── health ≤ 0 ──► Dead
```

- **`Idle`** — wanders to random points inside `roamRadius` (measured from the spawn
  point), pausing `roamPause` seconds between them. It notices the player when
  `distance ≤ detectionRadius` **and** no obstacle blocks the line of sight, then enters
  `Standby` and broadcasts the alert once. A point behind a wall is rejected and re-rolled,
  and a stuck wanderer gives up and picks a new one.
- **`Standby`** — the alert reaction. The enemy stops, turns to face the player at
  `standbyTurnSpeed`, and shows the "!" exactly once. It holds until
  `EnemyAlertUI` reports that the pop animation finished (the UI feeds its real
  `popDuration` into `SetAlertIndicatorDuration`; if no UI exists the serialized fallback
  is used), then waits `standbyHoldDuration` before committing to `Attack`.
- **`Attack`** — aware. Chases at `moveSpeed` while outside `attackRange`, then stops,
  faces the player and calls `StartAttack()` on `attackCooldown`. Because chasing and
  striking share one state, stepping in and out of range never replays the alert icon.
  The enemy gives up (returns to `Idle`) only past `CurrentDeaggroRadius`.
- **`Dead`** — added for UI/cleanup; the collider is disabled and the object is destroyed
  after `deathDestroyDelay`.

**Attack wind-up / animation frames.** `StartAttack()` consumes the cooldown and runs the
shared `attackWindUp` (0.25 s by default; the Dog and Rabbit variants use 0.66 s so one
8-frame attack clip at 12 fps lands its last frame on the hit) while `IsAttacking` keeps the
enemy stopped; then `PerformAttack()` runs. `EnemyVisualState` (`Idle`/`Walk`/`Attack`/`Die`)
drives `EnemySpriteAnimator` when the enemy has one, and falls back to the color tint for
archetypes without art. When you add an Animation Event on the attack clip's hit frame
calling `EnemyMelee.AnimationDealDamage()`, also tick `hitOnAnimationEvent` so the automatic
hit is skipped. `rotateVisual` is off by default: the sprite stays upright and only flips X
toward the player, and `GetFacingAngle` returns 0 so ranged enemies still fire.

**Getting hit always commits.** `TakeDamage` resolves the player, pins the chase leash to
`hitDistance + aggroLeashBuffer` (4 units by default) and wakes an idle enemy into
`Standby`, so a shot from outside `detectionRadius` still ends in a real chase. Neighbour
alerts pin the same leash, preventing the "! flashes, then back to roaming" bug. The
override is cleared whenever the enemy returns to `Idle`, so a player who outruns the new
leash can still lose it.

Being knocked back sets `IsKnockedBack` for the push duration. During that window the enemy
cannot attack (and the ranged archetype cannot fire), so heavy shots buy real space.

The alert broadcast uses `Physics2D.OverlapCircle` with a reused `Collider2D[]` and
`enemyLayerMask`, then calls `OnReceiveAlert(Transform)` on neighbours and **never
rebroadcasts** from `OnReceiveAlert`. That is what prevents infinite alert loops. Enemies
damaged while idle also wake, show the "!" once, broadcast once and pin their chase leash
to the firing distance, so a long-range hit always starts a real chase.

---

## `EnemyStatsSO` (`Roguelike/Enemy Stats`)

| Field (Inspector header) | Property | Default | Meaning |
| --- | --- | --- | --- |
| **Health** · maxHealth | `MaxHealth` | 30 | Health pool |
| **Movement** · moveSpeed | `MoveSpeed` | 2.5 | Chase speed (units/s) |
| **Movement** · roamRadius | `RoamRadius` | 2.5 | Wander radius around the spawn point (0 = stationary) |
| **Movement** · roamSpeedMultiplier | `RoamSpeedMultiplier` | 0.45 | Fraction of `moveSpeed` used while roaming |
| **Movement** · roamPause | `RoamPause` | 0.8 | Seconds paused at each roam point |
| **Perception** · detectionRadius | `DetectionRadius` | 5.5 | Idle notice distance |
| **Perception** · deaggroRadius | `DeaggroRadius` | 0 | Chase give-up distance; 0 derives `detectionRadius × 1.6` |
| **Perception** · alertBroadcastRadius | `AlertBroadcastRadius` | 6.5 | One-shot neighbour alert radius |
| **Combat** · attackRange | `AttackRange` | 1.2 | Stop/attack distance |
| **Combat** · attackDamage | `AttackDamage` | 8 | Damage per hit |
| **Combat** · attackCooldown | `AttackCooldown` | 1.2 | Seconds between attacks (min 0.05) |
| **Knockback** · mass | `Mass` | 1 | Rigidbody2D mass; divides knockback and collision shoves (min 0.05) |
| **Knockback** · knockbackResistance | `KnockbackResistance` | 0.2 | 0 = full push, 1 = immovable |

`OnValidate` clamps every value to a safe range. Assets can be edited during Play Mode.

---

## Base class behaviour

`EnemyBase : MonoBehaviour, IDamageable, IDamageableWithInfo`

| Kind | Member |
| --- | --- |
| Events | `Action<EnemyState> StateChanged` · `Action<EnemyBase,float,float> HealthChanged` · `Action<EnemyBase> Died` |
| Properties | `Stats` · `State` · `IsDead` · `IsAlive` · `IsKnockedBack` · `HomePosition` · `CurrentHealth` · `MaxHealth` · `Target` · `Body` |
| Public | `OnReceiveAlert(Transform)` · `OnAlertIndicatorShown()` · `SetAlertIndicatorDuration(float)` · `ApplyKnockback(Vector2,float,float)` · `TakeDamage(float)` · `TakeDamage(DamageInfo)` |
| Hooks | `protected abstract PerformAttack()` · `virtual UpdateIdle/UpdateStandby/UpdateAttack()` · `virtual bool CanDetectTarget()` · `virtual Die()` · `virtual OnDrawGizmosSelected()` |

**Movement** — `Awake` configures the `Rigidbody2D` (gravity 0, freeze rotation, continuous
collision, `mass` from the stat asset, `linearDamping` 0); `Update` decides, `FixedUpdate`
drives the body with acceleration-limited `AddForce` velocity matching
(`moveAcceleration` 60, `stopAcceleration` 90). Because velocity is never overwritten,
impulses and enemy collisions carry until steering blends them out. `StopMoving()` only
clears the steering target, so stops are a crisp brake rather than a teleport. `CircleCast2D`
against `obstacleLayerMask` slides the enemy along walls. That slide keeps the side it picked
when the wall is hit head-on (the tangent dot product is near zero), so the enemy cannot
alternate left and right against a flat wall. `Awake`/`Start` read health and
speed from the stat asset (the 2D replacement for initializing a `NavMeshAgent`).

**Facing** — with `rotateVisual` off the visual only mirrors on X, and only while
`|direction.x| > 0.15`. A near-vertical approach (player straight above or below) keeps the
last facing instead of flipping the sprite every frame, which is what reads as the enemy
shaking left/right.

**Sorting** — every enemy attaches a `SpriteYSorter` to its visual renderer (see
[09 — API reference](09-api-reference.md)), so the player,
enemies and training dummies share one order band (36..164) and overlap by Y. The authored
`SpriteRenderer` order of 5 is replaced at runtime; world-space HUD keeps higher orders:
health bars 200, alert icons 210, damage text 300.

**Detection** — distance to the resolved player plus a line-of-sight ray against
`obstacleLayerMask` (`CanDetectTarget`, overridable for enemies that sense through walls).
`playerTarget` is an optional explicit override; otherwise the enemy finds `PlayerStats` at
runtime and retries every 0.5 s.

**Knockback** — `TakeDamage` forwards the payload's `KnockbackDirection/Distance/Duration`
to `ApplyKnockback`, which scales by `knockbackScale` and `knockbackResistance`, then adds a
real `ForceMode2D.Impulse` (`Δv = distance / duration / mass`). `linearDamping = 1/duration`
bleeds the momentum off while steering is suspended for `IsKnockedBack`, so the body coasts,
bounces off walls and other enemies, then regains control. A zero direction falls back to
"away from the player". Archetypes and skills can also call `ApplyKnockback` directly.

**Damage aggro** — a hit resolves the player even when it came from outside
`detectionRadius`, extends the chase leash to `hitDistance + aggroLeashBuffer` and puts an
idle enemy into `Standby`. `UpdateAttack` de-aggros against `CurrentDeaggroRadius`, not the
raw stat value, so the enemy commits to the chase instead of dropping it on the next frame.

**Damage/death** — implements both damage interfaces, spawns `FloatingDamageTextSystem`
numbers, plays optional SFX, then disables the collider and destroys after
`deathDestroyDelay`, after puffing the white `HitParticles.SmokeBurst` and releasing a
rising `HitParticles.SoulEscape` ghost at the sprite centre. Death
also raises `KillEvents.EnemyKilled` with that position, so the player's kill reward drops
a `HealthPickup` where the enemy fell. Player crits arrive through `IDamageableWithInfo`.

**Gizmos** (Scene view, selected): green = roam circle around the spawn point, yellow =
detection, orange = alert broadcast, red = attack range. Tanker adds a cyan slam radius;
ranged marks the fire point.

**Pause** — `Update` and `FixedUpdate` early-out at `Time.timeScale == 0`.

---

## Archetypes

### `EnemyMelee`
Chase + single-target hit. The base handles fading in/out of range; `PerformAttack` only
applies `attackDamage` through the cached `IDamageable` and plays `AttackSound` (`Melee_Attack`).

### `EnemyTanker : EnemyMelee`
High-health/low-speed stats plus a committed slam:

- `windUpDuration` 0.7 s — stops, keeps turning at `windUpTurnSpeed` (540°/s).
- `slamRadius` 2.2 — non-allocating `Physics2D.OverlapCircle` over all layers, de-duplicated with a reused `HashSet`.
- Damage every distinct damageable once; `EnemyBase` allies are always skipped.
- `knockbackDistance` 2.5 over `knockbackDuration` 0.18 s — uses
  `PlayerTopDownMovement.ApplyKnockback`, with a dynamic-`Rigidbody2D` impulse fallback.
- `slamTargetMask` filters other damageables only; the player is always accepted even when
  its collider is not on the `Player` layer (empty mask = all layers).
- Keep the SO `attackCooldown` (for example 2.8 s) above the wind-up.
- Implements `IProjectileBlocker`: a player bullet still damages it but never pierces
  through to enemies behind it, whatever the charge tier.

### `EnemyRanged`
- In `Attack` it only stops to shoot when `distance ≤ attackRange` **and** a
  `Physics2D.Raycast` against `obstacleLayerMask` is clear; otherwise it keeps chasing.
- Stops, turns at `rotationSpeed` (540°/s), and fires only when within
  `aimToleranceDegrees` (8°); the cooldown is not consumed while still turning.
- Being knocked back interrupts the aim, so a heavy hit can deny a shot.
- `firePoint` falls back to a direct `FirePoint` child, then `Visual/FirePoint`, then the
  enemy transform.
- Losing range or LOS resumes the chase inside the same `Attack` state — no state bounce,
  so the "!" never replays while the player ducks behind a wall.
- Fires `EnemyProjectile` with `projectileSpeed` 9 × `projectileSpeedMultiplier` 3,
  `projectileLifetime` 4 and `projectileHitMask` (leave empty to use the projectile
  prefab's mask; set it to
  Player + Obstacle to override).

### `BossEnemy : EnemyBase` (runtime-spawned final boss)
Ranged-only boss used by `Level_10`. It never melees and never roams:

- Starts in the real `EnemyState.Idle` state (`CanDetectTarget()` is false) until
  `BossEncounter` calls `BeginFight(delay)`, so the cutscene and the short beat after it
  show a still, idle boss.
- During the fight it cycles an attack phase (`attackPhaseDuration` 4.5 s) and an idle
  breather (`restDuration` 1.4 s, `IsResting`). While resting it stops, faces the player
  and plays the idle clip, which gives the player a readable window.
- At the start of each idle breather it summons 1..`summonsPerRest` (2) random **prefab**
  minions (melee / ranged / tanker) in a `summonRadius` 2.5 ring around itself, capped at
  `maxLiveMinions` 4. Dead minions are pruned from its list through their `Died` events.
  The prefabs come from `BossMinionCatalog`; they keep their shipped art, stats, alert UI,
  `EnemyProjectile` prefab and auto health bars.
- Movement is deliberately predictable: straight in when farther than
  `preferredRange + rangeTolerance`, straight out when closer than
  `preferredRange - rangeTolerance`, otherwise a steady orbit
  (`strafeSpeedMultiplier` 0.75). The orbit direction flips only every
  `strafeFlipInterval` 6 s.
- Visuals are the Turtle pirate flipbook: idle 4 frames, walk 8, attack 8, played by
  `EnemySpriteAnimator` from `Resources/Boss/BossVisual.prefab`. The encounter scales the
  instance 1.2×. The old purple state tints survive only as the fallback used when that
  prefab is missing.
- `AttackWindUp` is 0.12 s and the stat cooldown is 0.55 s (~2 shots/s, kept deliberately
  low so the minions carry the pressure). Each shot is a runtime-built
  `EnemyProjectile` (`shotSpeed` 10, `shotLifetime` 4, `shotSize` 0.48, spawned at
  `muzzleOffset` 1.9 from the body) with the boss as owner, so its own colliders are
  ignored.
- Spawned by `BossEncounter` on scene load, so there is no `EnemyStatsSO` asset to wire:
  the encounter calls `EnemyStatsSO.CreateRuntime(...)` (health 500, speed 3.4,
  detection 30, deaggro 70, range 8.5, damage 6, cooldown 0.55, mass 3, resistance 0.45)
  and `BossEnemy.Configure(...)` while the object is inactive. The body visual is the
  `Resources/Boss/BossVisual.prefab` child (scale 0.59 × 1.2 ≈ 0.7), collider radius 1.05,
  and the standard auto health bar still applies; `BossEncounter` additionally shows the
  large HUD boss bar.

### `BossMinionCatalog` / `EnemyShots`
`BossMinionCatalog` is a small ScriptableObject at
`Assets/Resources/Boss/BossMinionCatalog.asset`. Its `minionPrefabs` array points at the
shipped variants (`EnemyMelee`, `EnemyRanged`, `EnemyTanker`), and
`Resources.Load<BossMinionCatalog>("Boss/BossMinionCatalog")` makes the boss able to
`Instantiate` them even though the prefabs live outside `Resources`. Referenced assets are
pulled into the build, so the prefabs stay the single source of truth for minion art,
stats, alert UI and projectiles.

`EnemyShots` builds a trigger bullet at runtime and is used only by the boss itself (which
has no authored projectile prefab). The bullet renders the `Resources/Boss/BossProjectile.png`
sprite (right-facing, centre pivot, 151 px per unit so the drawn bullet is 1 unit wide) and
falls back to the pink square when
that asset is missing. Prefab minions keep their own `EnemyProjectile` prefab.

### `EnemyProjectile`
Trigger-based 2D bullet: gravity 0, continuous collision, a hard lifetime, owner-collider
ignoring, and one `IDamageable` hit (a `consumed` flag prevents double damage from
multiple colliders in one physics step). Skips the shooter, every `EnemyBase` (friendly
fire off) and other enemy bullets. Layers outside `hitMask` are ignored (when the mask is
empty it hits everything except those exclusions). Player bullets are skipped too, so enemy
shots and the player's shots pass through each other. A zero `layers` value passed to
`Initialize` keeps the prefab's serialized `hitMask`. Optional `impactEffect`. Walls do not
delete it: the bullet snaps flush to the impact point and fades out over `wallFadeTime`
(5 s), while a damageable target removes it immediately. The lifetime is a countdown while
flying, so a stuck bullet always finishes its fade.

### `EnemyAlertUI`
World-space "!" icon. Subscribes to `EnemyBase.StateChanged` in `OnEnable` and unsubscribes
in `OnDisable`; shows **once** on `Standby`, hides immediately on `Idle`/`Dead`, and never
re-shows on `Attack` (set `hideWhenAttacking` to clear it the moment the chase starts).
`OnEnable` reports `popDuration` to the AI and the finished pop calls
`OnAlertIndicatorShown`, so `Standby` waits for the actual animation instead of guessing.
`LateUpdate` keeps it above the enemy and copies `Camera.main`'s rotation for billboarding.
A re-entrant `Show()` is ignored while the icon is already popping/holding. If no canvas is
assigned it creates a 64×64 world-space canvas (0.01 scale, sorting order 210) with a bold
TMP glyph. `displayDuration = 0` keeps it visible for the whole fight.

---

## Editor setup

> The five prefabs, three stat assets and layer assignments already ship in the project.
> The steps below document exactly what the installer builds, so you can inspect,
> customize, or rebuild a piece by hand. Running **Install Enemy AI** is the fast path.

### 1. Layers (already configured)

**Install Enemy AI** adds these User Layers and puts the player prefab on `Player`;
**Configure Enemy Layers In Level 01** assigns the scene's walls to `Obstacle`. Both have
already been applied to this project:

| Slot | Layer | Used for |
| --- | --- | --- |
| 8 | `Player` | Player colliders (projectile hit mask, future queries) |
| 9 | `Enemy` | Enemy colliders (alert broadcast mask) |
| 10 | `Obstacle` | Walls / sight blockers (LOS + steering) |

Verify them in **Edit > Project Settings > Tags and Layers**. `RoguelikePlayer.prefab` is
on `Player`; the four Level_01 walls are on `Obstacle`; enemy prefabs use `Enemy`.

Optionally open **Project Settings > Physics 2D > Layer Collision Matrix** and uncheck
`Enemy × Enemy` so a pack can overlap instead of shoving itself apart. Keep
`Enemy × Player` and `Enemy × Obstacle` checked. Layer queries still find enemies when the
matrix entry is off.

### 2. Stat assets (already included)

`Assets/ScriptableObjects/Enemies/` contains `EnemyStats_Melee`, `EnemyStats_Ranged` and
`EnemyStats_Tanker` with these values. To add another archetype, use
**Assets > Create > Roguelike > Enemy Stats**.

| Field | Melee | Ranged | Tanker |
| --- | --- | --- | --- |
| maxHealth | 40 | 25 | 150 |
| moveSpeed | 2.8 | 2.0 | 1.2 |
| roamRadius | 3 | 2 | 1.5 |
| roamSpeedMultiplier | 0.45 | 0.45 | 0.45 |
| roamPause | 0.8 | 0.8 | 0.8 |
| detectionRadius | 6 | 7 | 5 |
| deaggroRadius | 0 (auto = 9.6) | 0 (auto = 11.2) | 0 (auto = 8) |
| alertBroadcastRadius | 7 | 8 | 7 |
| attackRange | 1.1 | 6 | 1.8 |
| attackDamage | 8 | 6 | 18 |
| attackCooldown | 1.1 | 1.8 | 2.8 |
| mass | 1 | 0.85 | 2.5 |
| knockbackResistance | 0.15 | 0.1 | 0.65 |

Level_01's camera is orthographic size 6, so 5–8 unit radii cover a large part of the
arena. Shrink them if enemies aggro too early.

### 3. Base prefab (`Assets/Prefabs/Enemies/EnemyBase.prefab`)

The shipped base prefab matches this layout; rebuild it or edit it in Prefab Mode:

1. Create an empty GameObject `EnemyBase` at the origin; set its layer to `Enemy`.
2. Add **Rigidbody2D**: Body Type `Dynamic`, Gravity Scale `0`, Constraints `Freeze Rotation
   Z`, Interpolate `Interpolate`, Collision Detection `Continuous`.
3. Add **CircleCollider2D**: radius `0.4`, not a trigger.
4. Add a child `Visual` with a **SpriteRenderer** (`Art/PlaceholderSquare`, tint per
   archetype). Do not put a collider on it. `EnemyBase` auto-uses the first SpriteRenderer
   as its visual root, so the root itself never rotates.
5. Add a child `AlertUI` with **EnemyAlertUI** and this canvas hierarchy:
   - `EnemyAlertCanvas` → `Canvas` World Space, Sorting Order `40`, RectTransform scale `0.01`.
   - `CanvasGroup` with alpha `0`.
   - child `AlertIcon` → TextMeshProUGUI, text `!`, 72, Bold, orange, centered.
   - assign `canvasGroup`, `iconRoot`, `iconText` on the component.
6. Save the object as `Assets/Prefabs/Enemies/EnemyBase.prefab`.

> The base holds structure only. `EnemyBase` is abstract, so the concrete component is
> added on each variant. This lets changes to the body, collider and alert UI propagate.

### 4. Prefab Variants (already included)

The three variants already exist and are real Prefab Variants of `EnemyBase.prefab`. To
create another by hand: right-click `EnemyBase.prefab` → **Create > Prefab Variant**:

| Variant | Add component | Assign |
| --- | --- | --- |
| `EnemyMelee` | `EnemyMelee` (+ `EnemySpriteAnimator` for Dog) | Stats = Melee SO |
| `EnemyRanged` | `EnemyRanged` (+ `EnemySpriteAnimator` for Rabbit) | Stats = Ranged SO, Projectile = EnemyProjectile prefab (`Projectile Hit Mask` = Player + Obstacle) |
| `EnemyTanker` | `EnemyTanker` (+ `EnemySpriteAnimator` for Beetle) | Stats = Tanker SO; tune slam fields |

On every variant set:

- `Enemy Layer Mask` = `Enemy` (broadcast).
- `Obstacle Layer Mask` = `Obstacle` (LOS + avoidance). Do **not** include `Enemy` or
  `Player`, otherwise enemies block their own sight.
- `Player Target` = empty (auto-finds `PlayerStats`).
- `Visual Root` = the `Visual` child (or leave empty for auto-find).

For **EnemyRanged**, add `FirePoint` under `Visual` at local position `(1, 0, 0)` (the
`Visual` scale of `0.55` makes that the front edge of the Rabbit art) and assign it. The
visual turns toward the player, so the muzzle stays at the front.

For the art variants, add `EnemySpriteAnimator` to the variant root (or to a `Visual`
child for a runtime-built boss, as `Resources/Boss/BossVisual.prefab` does) and assign the
`idleFrames` / `walkFrames` / `attackFrames` arrays from `Assets/Art/Sprite/Enemy/`.

For **EnemyTanker**, the defaults are 0.7 s wind-up, 2.2 slam radius, 2.5 knockback over
0.18 s. `Slam Target Mask` can stay empty (all layers, enemies filtered) or be set to
`Player`; the player is always accepted even when its collider sits on another layer.

### 5. Enemy projectile prefab (already included)

`Assets/Prefabs/Enemies/EnemyProjectile.prefab`:

1. Empty GameObject `EnemyProjectile`, layer `Default`.
2. **SpriteRenderer** — small placeholder square, scale `0.16`, orange tint.
3. **Rigidbody2D** — Dynamic, Gravity Scale `0`, Continuous, Interpolate.
4. **CircleCollider2D** — radius `0.5` with root scale `0.16`, **Is Trigger**.
5. **EnemyProjectile** — `defaultLifetime` 4, `wallFadeTime` 5, `hitMask` = `Player` + `Obstacle`,
   optional impact effect.
6. The Ranged variant already references it.

### 6. Place in the level

1. Open `Assets/Scenes/Level_01.unity`.
2. Put instances under `Gameplay` (for example `Gameplay/Enemies`) away from the player.
3. Confirm walls are on `Obstacle` and have `BoxCollider2D`/`EdgeCollider2D` colliders.
4. Press **Play** directly — `LevelBootstrap` promotes the scene to `Playing`.

### 7. Test checklist

- [ ] Leave an enemy alone: it wanders inside the green roam gizmo, pauses, and picks a new
      point without walking into walls.
- [ ] Dog, Rabbit and Beetle (tanker) show their art, not the colored square: idle frames
      loop while standing, walk frames play while roaming/chasing, the attack clip plays once
      per swing, and the sprite freezes on the last frame when killed.
- [ ] Walk into a melee enemy's yellow gizmo → it stops, turns, shows `!` **once**, holds for
      the pop + `standbyHoldDuration`, then chases and attacks; player HP drops (0.5 s player
      i-frames apply).
- [ ] Attack, back out of range, re-enter → the `!` does **not** replay.
- [ ] Snipe an idle enemy from outside its yellow detection gizmo → it shows `!` once and
      chases; it does not flash `!` and drop straight back to roaming.
- [ ] Stand outside enemy B's detection but inside enemy A's → damaging/alerting A wakes B
      once (orange gizmo), and B also shows a single `!`.
- [ ] Shoot an enemy that is charging at you head-on → the impulse cancels its approach
      (momentum is added, not overwritten).
- [ ] Push two enemies into each other → the lighter one is shoved aside; the tanker holds
      its ground.
- [ ] Shoot an enemy with a Low shot, then a High shot → the heavy shot pushes it noticeably
      farther; the tanker barely moves.
- [ ] Shoot a charging ranged enemy mid-aim → the knockback denies its shot.
- [ ] Break line of sight to a ranged enemy behind a wall → no shots, it closes in; step
      into the open → it stops, turns, fires.
- [ ] Enemy projectile sticks to a wall and fades out, disappears on the player; it never hits other enemies.
- [ ] Tanker winds up, slams within the cyan gizmo, damages and knocks the player back.
- [ ] Damage each archetype → its floating health bar appears with the correct fill/text,
      then fades out after 3.5 s without further hits.
- [ ] Kill an enemy → `!` clears, health bar hides, collider disables, object disappears
      after 0.35 s.
- [ ] Pause with `Esc` → enemies freeze (no movement, no attacks).

### Troubleshooting

| Symptom | Check |
| --- | --- |
| No `!` icon | TMP Essentials imported; camera tagged `MainCamera`; `EnemyAlertUI` present on the variant |
| Enemy is still a colored square | `EnemySpriteAnimator` missing on the variant root (or on the boss's `Visual`), or its `idleFrames`/`walkFrames`/`attackFrames` arrays are empty |
| Enemy art is huge or tiny | `Visual` local scale (`0.55` for the Dog/Rabbit art at 100 px per unit, `0.68` for Beetle) |
| `!` replays every time the player moves in and out of range | A custom archetype is calling `SetState(EnemyState.Standby)` or `EnterStandby()` from `UpdateAttack`, or calling `Show`-equivalent logic itself. Only `Idle → Standby` should enter standby |
| Enemy never leaves Standby | `EnemyAlertUI.popDuration` is very long, or a custom UI never calls `OnAlertIndicatorShown`; `alertIndicatorDuration` is the safety fallback |
| Enemies never notice | Active `PlayerStats` in the scene, or assign `playerTarget`; detection radius; `Obstacle Layer Mask` must not include the player |
| Enemies never roam | `roamRadius` > 0 and `roamSpeedMultiplier` > 0; the roam point is re-rolled when a wall blocks it |
| Melee attacks from too far / never | `attackRange` on the SO vs. gizmo |
| Ranged never fires | `projectilePrefab` assigned; `Obstacle Layer Mask` must not include `Enemy`; muzzle not inside a wall; not currently staggered |
| Bullets pass through walls | `projectileHitMask` includes `Obstacle`; walls have colliders |
| Enemies push through walls | Wall collider + `Obstacle` layer; `Obstacle Layer Mask` on the variant |
| Light and heavy shots push the same | Check `enemyKnockbackDistances` on the player prefab, then `mass` and `knockbackResistance` on the enemy's stat asset |
| Enemies skate/never stop | `stopAcceleration` too low, or a custom archetype keeps writing `linearDamping`; steering must be allowed to resume after `IsKnockedBack` |
| Enemies shove each other apart too hard | Raise `mass` on the bulky archetypes or uncheck `Enemy × Enemy` in the Physics 2D collision matrix |
| Alerts chain across the whole map | Lower `alertBroadcastRadius`; it is one-shot by design |
| Enemy spins/falls | Rigidbody Gravity Scale 0 and Freeze Rotation Z |

---

## Integration notes

- `PlayerStats` now implements `IDamageable` (`IsAlive => !IsDead`, existing
  `TakeDamage(float)`). No adapter component is needed.
- Player bullets already prefer `IDamageableWithInfo`, so crits spawn critical damage text
  on enemies.
- Enemy health bars: every `EnemyBase` creates a floating `EnemyHealthBarUI` in `Awake`
  when `showHealthBar` is on. The bar binds to `HealthChanged` / `Died`, so Melee, Ranged,
  Tanker and future archetypes inherit it with no prefab wiring; a bar added by hand is
  detected and left untouched. `TrainingDummy` keeps its own automatic bar.
- `StageController` gates the stage clear on every `TrainingDummy` and `EnemyBase` in the
  scene; when the last one dies the reward draft opens. A wave spawner added later must
  register new targets (the scan happens once at `Start`).
- `EnemyBase.DealDamage(target, amount, direction)` applies a hit and a damage-scaled push;
  melee and ranged archetypes use it so the player is shoved away from the attacker.
- The AI does not use tags, `NavMeshAgent`, or the AI Navigation package. Layer masks are
  the only required project configuration.
- To add another archetype, subclass `EnemyBase` (or `EnemyMelee`) and implement
  `PerformAttack`; see [11 — Extending the Game](11-extending-the-game.md#add-an-enemy-archetype).
