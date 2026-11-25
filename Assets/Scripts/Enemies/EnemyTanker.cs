using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Heavy melee variant. Inherits the chase/range/state behaviour from
/// <see cref="EnemyMelee"/> but replaces the quick hit with a telegraphed
/// ground slam: after a wind-up the tanker damages and knocks back every
/// damageable player target inside <see cref="slamRadius"/>.
///
/// Assign high-health, low-speed stats (for example 150 HP, 1.2 m/s) and keep
/// the stat asset's attack cooldown longer than <see cref="windUpDuration"/>.
///
/// Implements <see cref="IProjectileBlocker"/>: it still takes the hit, but the
/// shot stops there instead of piercing through to enemies behind it.
/// </summary>
public class EnemyTanker : EnemyMelee, IProjectileBlocker
{
    [Header("Tanker Slam")]
    [Tooltip("Seconds the tanker freezes and telegraphs the slam before impact.")]
    [Min(0f)]
    [SerializeField] private float windUpDuration = 0.7f;

    [Tooltip("Radius of the slam, measured from the tanker's position.")]
    [Min(0.1f)]
    [SerializeField] private float slamRadius = 2.2f;

    [Tooltip("How far the player is pushed away from the slam centre.")]
    [Min(0f)]
    [SerializeField] private float knockbackDistance = 2.5f;

    [Tooltip("Duration of the knockback push in seconds.")]
    [Min(0.01f)]
    [SerializeField] private float knockbackDuration = 0.18f;

    [Tooltip("Turn rate while winding up, in degrees per second.")]
    [Min(0f)]
    [SerializeField] private float windUpTurnSpeed = 540f;

    [Tooltip("Optional layer filter for the slam. Leave empty to scan all layers; enemies are always ignored.")]
    [SerializeField] private LayerMask slamTargetMask;

    protected override string AttackSound => AudioNames.Tank_Attack;
    protected override string HitSound => AudioNames.Tank_Hit;
    protected override string DeathSound => AudioNames.Tank_Die;

    private const int SlamBufferSize = 32;
    private readonly Collider2D[] slamHits = new Collider2D[SlamBufferSize];
    private readonly HashSet<IDamageable> uniqueSlamTargets = new HashSet<IDamageable>();

    private Coroutine windUpRoutine;
    private bool isWindingUp;

    /// <summary>Starts the telegraphed slam. Re-entry is blocked until the routine finishes.</summary>
    protected override void PerformAttack()
    {
        if (isWindingUp || !HasTarget)
            return;

        windUpRoutine = StartCoroutine(WindUpThenSlam());
    }

    /// <summary>
    /// While winding up the tanker must not chase or restart the slam, even if
    /// the player steps out of range mid-telegraph.
    /// </summary>
    protected override void UpdateAttack()
    {
        if (isWindingUp)
        {
            StopMoving();
            SetVisualState(EnemyVisualState.Attack);
            return;
        }

        base.UpdateAttack();
    }

    // The slam has its own wind-up; don't stack the shared attack delay on it.
    protected override float AttackWindUp => 0f;

    private IEnumerator WindUpThenSlam()
    {
        isWindingUp = true;
        StopMoving();
        SetVisualState(EnemyVisualState.Attack);

        float elapsed = 0f;

        while (elapsed < windUpDuration)
        {
            if (IsDead || !HasTarget)
                break;

            // Keep tracking the player during the telegraph so the slam feels
            // deliberate rather than locked to an old position.
            FaceDirection(ToTargetDirection(), windUpTurnSpeed);

            elapsed += Time.deltaTime;
            yield return null;
        }

        isWindingUp = false;
        windUpRoutine = null;

        if (IsDead || !HasTarget)
            yield break;

        Slam();
        SetVisualState(EnemyVisualState.Walk);
    }

    /// <summary>
    /// Damages and pushes every distinct IDamageable inside the slam radius.
    /// EnemyBase instances are skipped so the tanker cannot hit its allies.
    /// </summary>
    private void Slam()
    {
        // Query every layer, then filter below: the player collider is not
        // guaranteed to sit on slamTargetMask (same fallback as EnemyProjectile).
        int count = OverlapCircleMasked(
            transform.position, slamRadius, slamHits, Physics2D.AllLayers);

        int mask = slamTargetMask.value;
        uniqueSlamTargets.Clear();

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = slamHits[i];
            if (hit == null)
                continue;

            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null || !damageable.IsAlive)
                continue;

            // Friendly fire off: the tanker's own collider also lands in the query.
            if (damageable is EnemyBase)
                continue;

            // Always accept the player; the mask only filters other damageables.
            bool isPlayer = hit.GetComponentInParent<PlayerStats>() != null;
            if (!isPlayer && mask != 0 && (mask & (1 << hit.gameObject.layer)) == 0)
                continue;

            // A single character can own several colliders; only hit it once.
            if (!uniqueSlamTargets.Add(damageable))
                continue;

            Vector2 pushDirection = (Vector2)hit.bounds.center - (Vector2)transform.position;
            if (pushDirection.sqrMagnitude < 0.0001f)
                pushDirection = Vector2.up;

            damageable.TakeDamage(Stats.AttackDamage);
            ApplyKnockback(damageable, pushDirection.normalized);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AttackSound);
    }

    /// <summary>
    /// Uses the player's top-down knockback API when available, otherwise
    /// applies an equivalent impulse to any dynamic Rigidbody2D.
    /// </summary>
    private void ApplyKnockback(IDamageable damageable, Vector2 direction)
    {
        if (knockbackDistance <= 0f || knockbackDuration <= 0f)
            return;

        Component component = damageable as Component;
        if (component == null)
            return;

        PlayerTopDownMovement playerMovement = component.GetComponentInParent<PlayerTopDownMovement>();
        if (playerMovement != null)
        {
            playerMovement.ApplyKnockback(direction, knockbackDistance, knockbackDuration);
            return;
        }

        Rigidbody2D rigidbody2D = component.GetComponentInParent<Rigidbody2D>();
        if (rigidbody2D == null || rigidbody2D.bodyType != RigidbodyType2D.Dynamic)
            return;

        // distance / duration is the velocity change needed to cover the
        // requested distance before the push ends.
        rigidbody2D.AddForce(
            direction * (knockbackDistance / Mathf.Max(0.01f, knockbackDuration)),
            ForceMode2D.Impulse);
    }

    protected override void OnDisable()
    {
        if (windUpRoutine != null)
        {
            StopCoroutine(windUpRoutine);
            windUpRoutine = null;
        }

        isWindingUp = false;
        base.OnDisable();
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
        DrawRadiusCircle(transform.position, slamRadius);
    }
}
