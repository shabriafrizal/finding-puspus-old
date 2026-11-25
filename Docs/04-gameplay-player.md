# 04 — Gameplay: The Player

The roguelike player lives in `Assets/Scripts/Player` and ships as
`Assets/Prefabs/Player/RoguelikePlayer.prefab`.

## Rig layout

```text
RoguelikePlayer (tag: Player)
 ├── Rigidbody2D            Dynamic, gravityScale 0, freezeRotation Z
 ├── CircleCollider2D
 ├── PlayerInputReader      [DefaultExecutionOrder(-100)]
 ├── PlayerStats            base stats + additive bonuses + health
 ├── PlayerTopDownMovement  Character Sprite (Visual child) / Aim Pivot assigned
 ├── PlayerChargeShooter    Fire Point / Projectile Prefab assigned
 ├── SkillSlotController    added by the installer, or at runtime by PlayerStats
 ├── Visual (sprite, scale 0.61; root 0.9 → net 0.55) - animated by PlayerVisualState on the root
 ├── AimPivot
 │    ├── Gun (sprite)
 │    └── FirePoint
```

Component order matters: `PlayerInputReader` runs first (`-100`), then movement reads
`input.Move` in `FixedUpdate` and shooting/skills read attack/key state in `Update`.

---

## PlayerInputReader

Dependency-free input sampling (new Input System, direct device reads).

| Property | Source |
| --- | --- |
| `Move` (Vector2, clamped to 1) | WASD / arrows + gamepad left stick (dead-zone 0.2) + d-pad |
| `JumpPressed` / `JumpHeld` | Space / W / Up / gamepad south button (legacy platformer support) |
| `MouseScreenPosition` | `Mouse.current.position` |
| `AttackPressed` / `AttackHeld` / `AttackReleased` | Left mouse button edge/hold state |

---

## PlayerTopDownMovement

8-directional top-down movement with mouse facing.

- **Speed** — read fresh every `FixedUpdate` as `stats.GetMoveSpeed() * chargeSpeedMultiplier`,
  so upgrades and the charge penalty apply instantly. Velocity is written to
  `Rigidbody2D.linearVelocity`.
- **Aim** — `AimDirection` is the unit vector toward the mouse cursor. The character
  sprite flips on X (`flipSpriteTowardMouse`); the `aimPivot` child rotates 360°.
- **Recoil** — `ApplyKnockback(direction, distance, duration)` adds a decaying backward
  push *on top of* input movement (the player keeps control).
- **Dash** — `Dash(direction, distance, duration)` overrides velocity for the duration;
  walls still stop the body because it moves through the Rigidbody2D. A near-zero
  direction falls back to `AimDirection`. `IsDashing` and `DashDirection` expose the
  active dash for the visual state's stretch and dust.
- Dead players have their velocity zeroed.

| Public API | Used by |
| --- | --- |
| `Vector2 AimDirection { get; }` | Charge shooter (recoil direction), Dash fallback |
| `bool IsDashing { get; }` · `Vector2 DashDirection { get; }` | `PlayerVisualState` dash stretch and dust |
| `SetChargeSpeedMultiplier(float)` | `PlayerChargeShooter` while charging or reloading |
| `ApplyKnockback(Vector2, float, float)` | Shot recoil |
| `Dash(Vector2, float, float)` | Dash skill |

---

## PlayerChargeShooter

Hold LMB to charge, release to fire toward the cursor. `[RequireComponent]` pulls in
`PlayerStats`, `PlayerTopDownMovement` and `PlayerInputReader`.

**Tier timings** (serialized): Medium at `mediumTierTime` (0.5 s), High at
`highTierTime` (1.2 s). `ChargeProgress` = `holdTimer / highTierTime`.

**Per-tier arrays** (Low / Medium / High):

| Array | Default | Meaning |
| --- | --- | --- |
| `damageMultipliers` | 1.0 / 1.5 / 2.5 | × `PlayerStats.GetAttackDamage()` |
| `bulletSpeedMultipliers` | 1.0 / 1.3 / 1.8 | × `PlayerStats.GetBulletSpeed()` |
| `playerMoveSpeedMultipliers` | 1.0 / 0.7 / 0.4 | Slows the player while holding |
| `knockbackDistances` | 0.25 / 0.55 / 1.0 | Player recoil, world units over `knockbackDuration` (0.12 s) |
| `enemyKnockbackDistances` | 0.25 / 0.7 / 1.4 | Enemy push per hit, over `enemyKnockbackDuration` (0.14 s); reference units at mass 1, divided by the target's mass and resistance |

**Firing**

- Bullet visual scale = `(1 + tierIndex × 0.3) × GetBulletSize()`.
- **Multi Shot** — fires `max(1, stats.MultiShotCount)` bullets fanned across
  `multiShotSpread` degrees (12°), each rotating `firePoint.rotation` by a lerped angle.
- **Crits** — every bullet rolls `Random.value < GetCritChance()` independently; a crit
  multiplies that bullet's damage by `GetCritDamage()` and flags the projectile.
- **Recoil** — applied once per shot (not per bullet), opposite the aim direction. The
  charge tier's `enemyKnockbackDistances` value travels with each bullet instead.
- **Pierce** — High-tier bullets pass through up to **3** enemies; Low/Medium stop on the
  first hit. The first enemy takes full damage; every pierce after it takes **half** the
  bullet's main damage. Walls always stop the bullet, and the `EnemyTanker`
  (`IProjectileBlocker`) stops it too, even on a High-tier shot.
- **Enemy bullets** are ignored by both sides: player shots never stop on enemy projectiles,
  and enemy shots pass through the player's bullets.
- **Quill cost** — the player is the hedgehog and every shot throws one of her quills. It is
  free by default (`quillHealthCost` = 0); raising the field makes each shot spend that much
  HP through `PlayerStats.TrySpendHealth`, once per shot (Multi Shot still pays once total).
  The cost ignores i-frames and Bubble Shield. A shot that would leave her at 0 HP is
  refused, and dropping to that range mid-charge cancels the charge, so her own quills can
  never kill her.
- Fires `AudioNames.Player_Attack` through `AudioManager`.
- Losing focus mid-charge (button no longer held without a release edge) fires the shot
  instead of leaving the player permanently slowed; `OnDisable` also resets the charge.

**Ammo & reload** (serialized): `magazineSize` = 1, `reloadDuration` = 2 s and
`reloadMoveSpeedMultiplier` = 0.5. Every shot (including Multi Shot) spends one ammo. At zero
the automatic reload starts; attack input is ignored and movement is slowed to 0.5× until it
finishes. Exposed as `Ammo`, `MagazineSize`, `IsReloading`, `ReloadProgress` (the latter
drives `ReloadBarUI`); `OnAmmoChanged(current, max)` and `OnFired` notify listeners.

**Event:** `OnChargeProgress(ChargeTier tier, float progress)` — drives `ChargeBarUI`.
Fires with `(ChargeTier.None, 0)` on reset.

**Properties:** `CurrentTier`, `IsCharging`, `ChargeProgress`.

---

## Projectile

Straight-flying bullet. Prefab needs a `Rigidbody2D` (gravity 0) and a **trigger**
`Collider2D`.

```csharp
public void Initialize(float finalDamage, float finalSpeed, float scaleMultiplier, bool isCritical = false)
public void Initialize(float finalDamage, float finalSpeed, float scaleMultiplier,
    bool isCritical, float knockbackDistance, float knockbackDuration, int maxHits = 1)
```

- Sets `Damage` / `IsCritical` / `KnockbackDistance` / `KnockbackDuration`, scales the
  transform, launches along `transform.right`, self-destructs after `lifeTime` (3 s). The
  short overload is kept for callers that do not want knockback. `maxHits` (1..3) controls
  piercing; each distinct `IDamageable` is damaged once. The first target takes the full
  `Damage`; each pierced target beyond it takes half (`PierceDamageMultiplier` 0.5).
- **No tunnelling:** every `FixedUpdate` sweeps a `CircleCast` from the previous physics
  position to the current one and processes hits in order. The trigger callback is kept as
  a fallback, and a per-target duplicate guard prevents double damage.
- `OnTriggerEnter2D`: ignores the player (tag `Player`, `PlayerStats` or `PlayerHealth`
  in parents) and other `Projectile`s (so Multi Shot bullets don't destroy each other at
  the shared spawn point), damages the first `IDamageable` found in parents — via
  `IDamageableWithInfo.TakeDamage(DamageInfo)` when implemented (forwards the crit flag,
  the impact direction and the charge-tier knockback), else `IDamageable.TakeDamage(float)`.
  A non-damageable collider (wall) stops the bullet: it snaps flush to the impact
  point and fades out over `wallFadeTime` (5 s) instead of vanishing; after `maxHits`
  enemies it is destroyed at once.

---

## Player visual state

`PlayerVisualState` is added at runtime by `PlayerStats` when the prefab lacks it. It plays
the player's sprite flipbook for **Idle / Walk / Charge / Attack / Reload** (priority:
Attack > Reload > Charge > Walk > Idle), with `PlayerAnimState Current` exposing the state.
Idle, Walk, Charge and Reload loop; Attack plays once per shot and holds its last frame.

- **Clips** — `idleFrames` (4) · `walkFrames` (8) · `chargeFrames` (2) · `attackFrames` (8) ·
  `reloadFrames` (6) on the player prefab, sliced from the cat-archer sheets in
  `Assets/Art/Sprite/Player/`. Idle is also the death pose. Charge loops the two deepest
  bow-draw attack frames at 4 fps while the button is held; reload plays its own sheet once
  over the 2 s reload.
- **Frame rates** — `framesPerSecond` (10) for idle/walk/attack, `chargeFramesPerSecond` (4)
  and `reloadFramesPerSecond` (3) so the 6-frame reload clip lasts the 2 s reload.
- **Attack window** — `OnFired` extends the Attack state to the clip's own length
  (`attackFrames.Length / framesPerSecond`, at least `attackFlashDuration`) and restarts the
  clip, so a shot always shows the full recoil sequence.
- **Fallback** — when no clips are assigned, the component keeps the color placeholder:
  `walkColor` · `chargeColor` · `attackColor` · `reloadColor` · `deadColor` (state tints).
  The shipped prefab uses a `Visual` child (scale 0.61 under the 0.9 root, net 0.55) so the
  cat art matches the melee/ranged enemy sprites at about 1.4 units tall. The attack sheet is
  imported at 70 PPU (the others are 100) because its art is drawn ~30% smaller; that keeps
  the character the same size while attacking/charging.

**Hit feedback** — `PlayerStats.TakeDamage` calls `PlayerVisualState.Flash()`: the sprite
blends `hitColor` over the current clip for `hitFlashDuration` (0.1 s), pops to
`hitScale` (1.12×) before returning over `hitScaleDuration` (0.15 s), and fires
`HitParticles.Burst` on the body. The pop writes the visual sprite's transform scale, so on
the shipped prefab it only pops the `Visual` child, not the collider.

**Squash & stretch** — one scale write per frame composes the hit pop with the animation
squash, so the two never fight: Walk bobs vertically (`walkSquash` 0.08 at 8 Hz), Idle
breathes gently (`idleBreath` 0.02 at 1.5 Hz), and a dash stretches along its dominant
axes (`dashStretch` 0.35) while squeezing the other axis. On dash start and every
`dashDustInterval` (0.06 s) `HitParticles.DashDust` puffs dust at the sprite's feet,
kicked opposite the dash direction. All values are authored defaults on the prefab; set
`walkSquash`/`idleBreath`/`dashStretch` to 0 to disable each effect.

---

## AimCameraTarget

Moves the scene transform that the Cinemachine camera follows. The target stays on the
player and slides toward the mouse cursor, so the camera reveals more of the aim direction
while the player stays near the middle of the screen. Install the whole rig with
**Tools > Roguelike Kit > Install Aim Camera**; the camera is a `CinemachineCamera` with a
`CinemachinePositionComposer` (0.25 damping), and this component drives its Follow target.

- **Screen-space lead** — `(cursorScreenPos − screenCentre) × (2 × orthographicSize /
  screenHeight)`, so the offset depends only on where the cursor sits on screen. A
  world-space player→cursor midpoint would feed back into itself: moving the camera also
  moves the cursor's world position, and the camera chases what it is dragging. Screen
  space has no such loop.
- **Bounded** — `deadZoneRadius` (0.5 world units) is subtracted from the cursor distance,
  the remainder is scaled by `lookAheadStrength` (0.35), then clamped to `maxLookAhead`
  (3 world units). The lead tapers to zero at the dead-zone edge instead of jumping.
- **Smoothing** — `Vector3.SmoothDamp` on the offset only (`smoothingTime` 0.18 s), so
  mouse flicks ease in without delaying the player's own movement (Cinemachine handles the
  rest). `Time.timeScale == 0` freezes the target; `snapOnStart` places it on the player on
  the first frame.
- **Fallbacks** — auto-finds `PlayerTopDownMovement`, its `PlayerInputReader` and
  `Camera.main`; reads `Mouse.current` directly when no input reader is assigned; returns
  zero lead for a perspective camera.

| Field | Default | Meaning |
| --- | --- | --- |
| `player` | auto | Player transform to sit on |
| `input` | auto | Source of `MouseScreenPosition` |
| `aimCamera` | `Camera.main` | Orthographic camera whose view defines the screen→world scale |
| `lookAheadStrength` | 0.35 (0–0.75) | Fraction of the cursor distance used as lead |
| `maxLookAhead` | 3 | World-unit clamp on the lead |
| `deadZoneRadius` | 0.5 | Cursor distance ignored before the lead starts |
| `smoothingTime` | 0.18 | `SmoothDamp` time for the lead |
| `snapOnStart` | true | No slide-in on scene start |

---

## PlayerStats

The roguelike stat block: base stats + one additive bonus pool (`StatBlock`), float
health, shield charges and Multi Shot count. It implements `IDamageable`
(`IsAlive => !IsDead`), so the enemy AI can damage the player through the same contract
used by player projectiles.

**Base stats (serialized):** Max Health 100, Attack Damage 10, Move Speed 6,
Bullet Speed 12, Bullet Size 1, Crit Rate 10%, Crit Damage 150%.

**Regeneration (serialized):** `regenAmount` 1 HP every `regenInterval` 5 s while
injured. The timer only runs below max health (a full-health player waits a fresh
interval after the next hit) and freezes during pauses because it uses `Time.deltaTime`.

**Kill reward (serialized):** `healthPerKill` 10 HP per kill, capped at max health. The
kill drops a `HealthPickup` at the death position instead of healing instantly; the pickup
absorbs into the player when they come within 4 units and heals on contact. `PlayerStats`
listens to the global `KillEvents.EnemyKilled` (subscribed in `OnEnable`), so every target
counts — enemies, runtime-spawned bosses and training dummies.

**Dynamic getters** — `base × (1 + Σ picked bonuses)`, except Crit Rate which is flat
`base + Σ picked bonuses`:

`GetMaxHealth()` · `GetAttackDamage()` · `GetMoveSpeed()` · `GetBulletSpeed()` ·
`GetBulletSize()` · `GetCritChance()` (clamped 0..1) · `GetCritDamage()`

**Events**

| Event | Payload |
| --- | --- |
| `OnStatsUpdated` | — (drives `StatsDebugUI`) |
| `OnHealthChanged` | `(float current, float max)` |
| `OnPlayerDied` | — |
| `OnShieldBlocked` | — (Bubble Shield consumed a hit) |

**Methods**

| Method | Behavior |
| --- | --- |
| `ApplyUpgrade(UpgradeData)` | Stat cards only (active skills are handled by `StageUpgradeUI`). A **Max Health** pick also heals the gained amount immediately; the bonus is saved to `RunState` so it survives the next level |
| `TakeDamage(float)` / `TakeDamage(DamageInfo)` | Ignored while dead, during `invulnerabilityDuration` (0.5 s), or absorbed by a **Shield Charge** (one per hit). Plays `AudioNames.Player_Hit`; death plays `deathSFX` (no library entry yet) and triggers `GameManager.TriggerGameOver()`. A `DamageInfo` with knockback also pushes the player through `PlayerTopDownMovement.ApplyKnockback` |
| `Heal(float)` / `ResetHealth()` | Clamp to max; reset also clears shields/multishot and invulnerability |
| `TrySpendHealth(float)` | Pays an attack cost (off by default: `quillHealthCost` = 0). Bypasses i-frames and shields; returns `false` when the cost would leave 0 HP (or she is already dead), so the shot is never taken |
| `SetShieldCharges(int)` / `SetMultiShotCount(int)` | Written by `SkillSlotController` |

`Awake` also calls `EnsureSkillSlots()` — adds a `SkillSlotController` when the prefab
lacks one, so `1`/`2`/`3` always work. `Awake` also restores the run's stat bonuses from
`RunState` and the carried health from the last `GoalZone`, so picks and HP continue into
the next level.

---

## Legacy platformer components

`PlayerMovement` (acceleration + coyote time 0.1 s + jump buffer 0.12 s, overlap-circle
ground check) and `PlayerHealth` (int health, static `OnHealthChanged`/`OnPlayerDied`
events) belong to the original jam demo. They are **not used by the level scenes** but
remain working examples — `DamageOnTouch` still targets `PlayerHealth` (with a `PlayerStats`
fallback), and `GoalZone` accepts either `PlayerStats` (top-down) or `PlayerHealth`.
