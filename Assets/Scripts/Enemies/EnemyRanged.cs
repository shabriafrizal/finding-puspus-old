using UnityEngine;

/// <summary>
/// Ranged enemy. In <see cref="EnemyState.Attack"/> it closes the distance
/// until the player is both inside <see cref="EnemyStatsSO.AttackRange"/> and
/// visible through the obstacle mask, then stops, smoothly turns on Z toward
/// the player and fires <see cref="EnemyProjectile"/> from a fire point.
/// Losing line of sight resumes the chase instead of leaving the attack state,
/// so the alert indicator is not replayed every time the player breaks cover.
///
/// Assign mid-range, lower-health stats (for example 25 HP, 2 m/s, 6 m range)
/// and keep the projectile prefab on the Enemy layer-free "Default" layer.
/// </summary>
public class EnemyRanged : EnemyBase
{
    [Header("Ranged")]
    [SerializeField] private EnemyProjectile projectilePrefab;

    [Tooltip("Muzzle transform. Falls back to a child named FirePoint, then to this transform.")]
    [SerializeField] private Transform firePoint;

    [Tooltip("Smooth Z-axis turn rate while lining up a shot.")]
    [Min(0f)]
    [SerializeField] private float rotationSpeed = 540f;

    [Min(0.1f)]
    [SerializeField] private float projectileSpeed = 9f;

    [Tooltip("Multiplier on projectileSpeed. 3 = three times the base speed.")]
    [Min(0.1f)]
    [SerializeField] private float projectileSpeedMultiplier = 3f;

    [Min(0.1f)]
    [SerializeField] private float projectileLifetime = 4f;

    [Tooltip("How close the visual must face the player before the shot is fired.")]
    [Range(0f, 45f)]
    [SerializeField] private float aimToleranceDegrees = 8f;

    [Tooltip("Layers the fired projectile may hit (usually Player + Obstacle). Leave empty to hit everything except enemies.")]
    [SerializeField] private LayerMask projectileHitMask;

    protected override string AttackSound => AudioNames.Range_Attack;
    protected override string HitSound => AudioNames.Range_Hit;
    protected override string DeathSound => AudioNames.Range_Die;

    private bool warnedMissingProjectile;

    /// <summary>
    /// Resolves the muzzle once. Explicit assignment wins; otherwise a direct
    /// FirePoint child, the conventional Visual/FirePoint child, then the root.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        if (firePoint != null)
            return;

        // Prefer a direct child, then the conventional Visual/FirePoint child
        // (the generated variant puts the muzzle under Visual so it turns with
        // the sprite), then the enemy root.
        Transform found = transform.Find("FirePoint");

        if (found == null)
            found = transform.Find("Visual/FirePoint");

        firePoint = found != null ? found : transform;
    }

    /// <summary>
    /// Attack: reposition until a shot is possible, then stop, rotate smoothly
    /// and fire on cooldown once aligned. Dropping out of range or line of sight
    /// simply resumes the chase — no extra state, and no repeated "!".
    /// </summary>
    protected override void UpdateAttack()
    {
        if (IsAttacking)
        {
            StopMoving();
            return;
        }

        if (!IsTargetValid())
        {
            EnterIdle();
            return;
        }

        if (DistanceToTarget > CurrentDeaggroRadius)
        {
            EnterIdle();
            return;
        }

        if (!CanAttackTarget())
        {
            ChaseTarget(Stats.MoveSpeed);
            return;
        }

        StopMoving();

        // A staggered shooter cannot line up a shot; this is the payoff for
        // landing a heavy charged hit.
        if (IsKnockedBack)
            return;

        Vector2 direction = ToTargetDirection();
        FaceDirection(direction, rotationSpeed);

        if (!IsAttackReady)
            return;

        // Do not consume the cooldown until the body is actually aimed; ranged
        // enemies that snap-fire while turning look broken and miss often.
        if (GetFacingAngle(direction) > aimToleranceDegrees)
            return;

        StartAttack();
    }

    /// <summary>Spawns one projectile along the fire point's line to the player.</summary>
    protected override void PerformAttack()
    {
        if (!IsTargetValid())
            return;

        if (projectilePrefab == null)
        {
            if (!warnedMissingProjectile)
            {
                Debug.LogWarning($"{name}: EnemyRanged has no projectile prefab assigned.", this);
                warnedMissingProjectile = true;
            }

            return;
        }

        Vector2 origin = firePoint != null ? firePoint.position : (Vector2)transform.position;
        Vector2 direction = (Vector2)Target.position - origin;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction.Normalize();

        EnemyProjectile projectile = Instantiate(projectilePrefab, origin, Quaternion.identity);
        projectile.Initialize(
            Stats.AttackDamage,
            direction,
            projectileSpeed * projectileSpeedMultiplier,
            projectileLifetime,
            gameObject,
            projectileHitMask);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AttackSound);
    }

    /// <summary>True when the player is inside range and no obstacle blocks the shot.</summary>
    private bool CanAttackTarget()
    {
        if (!IsTargetValid() || DistanceToTarget > Stats.AttackRange)
            return false;

        Vector2 origin = firePoint != null ? firePoint.position : (Vector2)transform.position;
        Vector2 toTarget = (Vector2)Target.position - origin;
        float distance = toTarget.magnitude;

        if (distance < 0.001f)
            return true;

        return HasLineOfSight(origin, toTarget / distance, distance);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        // Fire point position helps line up the muzzle in the Scene view.
        if (firePoint == null)
            return;

        Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
        Gizmos.DrawWireSphere(firePoint.position, 0.08f);
    }
}
