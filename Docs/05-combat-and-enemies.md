# 05 — Combat & Enemies

Combat is interface-driven: projectiles know `IDamageable`, enemies know nothing about
projectiles. Presentation (damage numbers, health bars) hangs off events.

## Contracts (`Assets/Scripts/Combat`)

```csharp
public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(float amount);
}

public interface IDamageableWithInfo   // optional extension
{
    void TakeDamage(DamageInfo damage);
}

public interface IProjectileBlocker { }   // marker: absorbs the shot
```

`DamageInfo` is a readonly struct: `Amount` (float), `Mode` (`DamageMode.Default` or
`DamageMode.Critical`), `IsCritical`, plus optional knockback (`KnockbackDirection`,
`KnockbackDistance`, `KnockbackDuration`, `HasKnockback`). A zero direction means "away
from the attacker"; the single-argument constructor defaults to `Default` with no push.

`Projectile` prefers `IDamageableWithInfo` (forwarding the crit flag and the charge-tier
knockback rolled by `PlayerChargeShooter`) and falls back to the plain interface, so old
enemies keep working and simply ignore the push. Projectiles ignore the player and each
other, so Multi Shot's bullets can spawn from one fire point without instantly destroying
one another. A wall (a non-damageable collider) ends the shot by snapping the bullet flush
to the impact point and fading its sprites out over `wallFadeTime` (5 s).

`PlayerStats` also implements `IDamageable` (`IsAlive => !IsDead`), so enemy attacks call
the existing `TakeDamage(float)` without an adapter.

`KillEvents` is the one global "a target died" signal. `EnemyBase.Die()` and a
`TrainingDummy`'s death raise it with the death position, and `PlayerStats` listens to drop
a `HealthPickup` carrying `healthPerKill` (10 HP). Using one broadcast means kill rewards
also cover runtime-spawned targets (the boss) without any scene scan.

`HealthPickup` is the item form of the kill reward: a heart sprite
(`Resources/Particles/particle_heal`) that ping-pongs between `#5FE002` and `#C4DBB4` bobs
at the death spot, then absorbs into the player once they come within `MagnetRadius` (4)
and heals on contact. It emits `HitParticles.HealSparkles` while alive and a larger burst
when absorbed; it despawns after 20 s or if the player dies.

### Enemy AI kit (2D)

`Assets/Scripts/Enemies/` contains a full enemy system adapted to the project's 2D
top-down physics. It keeps the state-machine/data-asset architecture but uses
`Rigidbody2D` + `CircleCast2D` steering instead of a NavMesh. The matching prefabs and stat
assets ship in `Assets/Prefabs/Enemies` and `Assets/ScriptableObjects/Enemies`; **Tools >
Roguelike Kit > Install Enemy AI** regenerates missing assets.

- **`EnemyStatsSO`** (`Roguelike/Enemy Stats`) — health, speed, roam radius/pace, detection
  and de-aggro radii, alert broadcast radius, range, damage, cooldown, knockback resistance.
- **`EnemyBase`** — strict enum FSM (`Idle/Standby/Attack/Dead`), idle roaming, target
  acquisition, one-shot `Physics2D.OverlapCircle` alert broadcast, knockback stagger,
  damage/death, gizmos, virtual update hooks and `protected abstract PerformAttack()`.
- **`EnemyMelee`** — chase + single-target hit.
- **`EnemyTanker : EnemyMelee`** — telegraphed AoE slam with knockback; also an
  `IProjectileBlocker`, so piercing shots stop on it.
- **`EnemyRanged`** — range + `Physics2D.Raycast` line-of-sight check, smooth facing, fires
  `EnemyProjectile`.
- **`BossEnemy : EnemyBase`** — final-boss archetype, ranged only: stays idle until
  `BeginFight`, then holds a `preferredRange`, retreats when crowded, orbits steadily while
  firing, and takes an idle breather between attack phases. During each breather it summons
  random melee / ranged / tanker **prefabs** (loaded through `BossMinionCatalog`). Its body
  plays the Turtle pirate flipbook (`Resources/Boss/BossVisual.prefab`); the colour tints remain
  only as the missing-art fallback. Built and spawned at runtime by `BossEncounter` (Level_10)
  with an `EnemyStatsSO.CreateRuntime(...)` tuning asset, so the boss itself needs no scene
  wiring.
- **`EnemyProjectile`** — trigger bullet with lifetime, owner/enemy filtering and one
  `IDamageable` hit. It sweeps a `CircleCast` each physics step so the 3× speed cannot
  tunnel through the player, and the player is accepted even if its layer is not in
  `hitMask`. A hit applies `DamageInfo` knockback through `PlayerStats`. A wall hit sticks
  the bullet flush to the surface and fades it out over `wallFadeTime` (5 s) instead of
  deleting it on the spot.
  (`Projectile.cs` was already taken by the player's gun.)
- **`EnemyAlertUI`** — world-space `!` subscribed to `EnemyBase.StateChanged`, shown once
  per alert, reporting its pop duration back to the AI, billboarded in `LateUpdate`.
- **`EnemySpriteAnimator`** — optional flipbook player: `idleFrames` / `walkFrames` /
  `attackFrames` at `framesPerSecond` (12), driven by `EnemyBase.SetVisualState`. The
  shipped Dog (melee), Rabbit (ranged), Beetle (tanker) and Turtle (boss) art use it;
  archetypes without art keep the color tint.
- **Hit feedback** — `EnemyBase.TakeDamage` flashes the sprite `hitFlashColor` for
  `hitFlashDuration` (0.1 s), pops it to `hitScale` (1.2×) for `hitScaleDuration`
  (0.15 s) and fires `HitParticles.Burst` at the sprite centre, for every archetype.
  The same scale write adds procedural squash & stretch: Walk bobs (`walkSquash` 0.08),
  Idle breathes (`idleBreath` 0.02) and the attack wind-up stretches vertically
  (`attackStretch` 0.15 for 0.2 s).
- **Death effect** — `EnemyBase.Die()` puffs the white `HitParticles.SmokeBurst` at the
  sprite centre and sends one `HitParticles.SoulEscape` ghost drifting upward while the
  corpse waits out `deathDestroyDelay`.

`OnReceiveAlert` never rebroadcasts, which prevents alert loops. Enemies that take damage
wake, broadcast once and commit to the chase even when the hit came from outside their
detection radius (the chase leash is pinned to the firing distance). `EnemyBase` and
`EnemyProjectile` respect `Time.timeScale == 0`. See
[12 — Enemy AI](12-enemy-ai.md) for the layer setup, sample stats, prefab variants and test
checklist.

### Implementing an enemy

```csharp
public class MyEnemy : MonoBehaviour, IDamageable, IDamageableWithInfo
{
    public bool IsAlive => health > 0f;
    public void TakeDamage(float amount) => TakeDamage(new DamageInfo(amount));
    public void TakeDamage(DamageInfo damage)
    {
        health -= damage.Amount;
        FloatingDamageTextSystem.Spawn(transform.position, damage);
        // die, play effects, raise events...
    }
}
```

---

## TrainingDummy (`Assets/Scripts/Demo/TrainingDummy.cs`)

The destructible stage target. Implements both damage interfaces.

- **Health** — `maxHealth` 25 (serialized); `CurrentHealth`, `MaxHealth`, `IsAlive`.
- **Events** — `Damaged(TrainingDummy, float current, float max)` on every hit;
  `Killed(TrainingDummy)` once on death.
- **Visuals** — body color lerps `healthyColor → deadColor` with health ratio.
- **Hit feedback** — every hit resets the health tint to a brief `hitFlashColor` blink and
  plays a scale pop (`hitScale` 1.15) plus a Z tilt (`hitTiltAngle` 12°) over
  `hitAnimationDuration` 0.15 s; both return exactly to the rest pose. The tilt leans away
  from the incoming knockback when the payload has one, otherwise it alternates sides.
- **Damage text** — spawns via `FloatingDamageTextSystem` above the collider
  (`showDamageText`, `damageTextOffset`).
- **Health bar** — `Awake` creates an `EnemyHealthBarUI` when `showHealthBar` is on and
  none is attached (keeps hand-placed dummies working; generated levels get serialized
  bars from the builder).
- **Death** - puffs the white `HitParticles.SmokeBurst`, sends a rising `HitParticles.SoulEscape`
  ghost, raises `KillEvents.EnemyKilled` so the dummy drops the player's health pickup,
  disables its collider and destroys itself after 0.2 s.

A reusable prefab lives at `Assets/Prefabs/Targets/TrainingDummy.prefab` (placeholder sprite
+ `BoxCollider2D` + `TrainingDummy`); drop it into any level or spawn it from a wave.

## StageController (`Assets/Scripts/Demo/StageController.cs`)

Runs the per-level flow. At `Start` it collects every `TrainingDummy` and `EnemyBase` in
the scene once (no per-frame scan) and subscribes to `Killed` / `Died`. When the last
target dies it opens the upgrade draft (`StageUpgradeUI.OpenUpgradeScreen()`). The exit
`GoalZone` stays disabled until the picked card fires `OnUpgradeApplied`, so the reward
cannot be skipped. `ForceWinStage()` backs the on-screen **Win Stage** debug button.
`RewardOnClear` (default `true`) turns the draft off; `BossEncounter` sets it to `false` on
`Level_10` so the boss clear unlocks the exit and the boss victory screen owns the finish.

Enemy hits use `EnemyBase.DealDamage(target, amount, direction)`: it sends a `DamageInfo`
with a push of `damage * 0.24` units over 0.15 s, so melee and ranged hits shove the player
away from the attacker. The tanker keeps its own bigger slam push.

## Hazards & goals

- **`GoalZone`** - level exit trigger. When the player enters, it stores the player's current
  health in `RunState` and loads `nextSceneName` (or fires `GameManager.TriggerVictory()`
  when empty). Detects both `PlayerStats` (the top-down player) and `PlayerHealth` (the
  platformer demo). Level scenes keep it inactive until `StageController` unlocks it after
  the reward. While active and off-screen it draws a pulsing HUD arrow on the shared canvas
  pointing at the exit; the arrow uses `arrowSprite` (an up-pointing image) or a generated
  triangle placeholder, and disappears once the exit is on screen.
- **`DamageOnTouch`** (legacy demo) - damages `PlayerHealth` (or, falling back, `PlayerStats`) on a
  `tickInterval` (0.8 s) while a collider stays in contact. Works with collision or
  trigger 2D callbacks.
- **`DemoDebugButtons`** (legacy demo) - HUD test helpers: `DamagePlayer(int)`, `AddScore(int)`,
  `TriggerVictory()`, `TriggerGameOver()`.

---

## Floating damage text (`Assets/Scripts/UI`)

**`FloatingDamageTextSystem`** spawns world-space damage numbers; creates its own
world-space canvas (sorting order 300, above the health bars at 200 and alert icons at
210) and even its own runtime instance, so no scene
wiring is required:

```csharp
FloatingDamageTextSystem.Spawn(worldPosition, amount, DamageMode.Critical);
FloatingDamageTextSystem.Spawn(worldPosition, damageInfo);   // DamageInfo overload
```

Styles are serialized per mode (`DamageTextStyle`):

| Field | Default | Critical |
| --- | --- | --- |
| `fontSize` | 40 | 64 |
| `color` | `#D58D5A` (terracotta) | `#643C29` (dark brown) |
| `fontStyle` | Normal | Bold |
| `lifetime` | 0.85 s | 1.1 s |
| `riseDistance` | 1.2 | 1.8 |
| `fadeStart` | 0.6 | 0.68 |
| `scaleCurve` | gentle pop | hard overshoot (0.35 → 1.65 → 1.0) |
| `shakeAmplitude` / `shakeFrequency` | 0 / 25 | 0.12 / 32 |
| `rotationAmplitude` | 0 | 9° |

Add the component to a scene object to tune these in the Inspector; spawns get a small
random horizontal jitter (`horizontalJitter`, 0.15) so rapid hits don't stack.

**`FloatingDamageText`** animates one number: smoothstep rise, curve-based scale pop,
decaying sine shake/rotation, alpha hold until `fadeStart` then linear fade;
self-destroys at the end of its lifetime.

---

## Enemy health bars (`Assets/Scripts/UI/EnemyHealthBarUI.cs`)

World-space bar that floats above an enemy (follow + face-camera in `LateUpdate`).

**Visibility model**

1. Starts **hidden** (`startVisible = false`).
2. Any damage **snaps to full opacity** and restarts the inactivity timer.
3. After **3 s** (`hideDelay`) without damage, opacity lerps to 0 over **0.5 s**
   (`fadeDuration`).
4. On death the bar hides immediately (the dummy destroys itself 0.2 s later; enemies
   after `deathDestroyDelay`, 0.35 s by default).

**Driving it**

- Automatically: `Bind` subscribes to `TrainingDummy.Damaged` / `Killed` or
  `EnemyBase.HealthChanged` / `Died`, so every enemy archetype is covered.
- Manually, from a custom `IDamageable` that does not use either base type:
  - `ApplyDamage(current, max)` — update fill/text *and* restart visibility.
  - `SetHealth(current, max)` — update fill/text only (e.g. healing).
  - `NotifyDamaged()` / `Show()` — restart the timer at full opacity.
  - `HideImmediately()` — skip the delay.

**Creation** — `EnemyHealthBarUI.CreateWorldSpace(TrainingDummy | EnemyBase target,
fillSprite = null, font = null)` builds the canvas/background/fill/label hierarchy under
the enemy at runtime (140×20 px at 0.01 scale, sorting order 200). `EnemyBase.Awake`
creates one automatically when `showHealthBar` is on and none is attached, so every
Melee/Ranged/Tanker variant and any custom archetype gets the same bar with no per-prefab
UI wiring. The editor menu **Tools > Roguelike Kit > Add Enemy Health Bars** does the same
for every bar-less `TrainingDummy` or `EnemyBase` in the open scene, with serialized
sprite references.

**Inspectors of note:** `Opacity`, `IsHidden`, `TimeSinceDamage`.
