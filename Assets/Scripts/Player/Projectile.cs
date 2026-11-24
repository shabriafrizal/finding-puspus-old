using UnityEngine;

/// <summary>
/// Straight-flying bullet spawned by PlayerChargeShooter. Initialize() sets
/// the damage, speed, size and knockback for the charge tier. The projectile
/// ignores the player, stops on the first damageable it touches, and sticks to
/// walls while fading out. The prefab needs a trigger Collider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float lifeTime = 3f;

    [Tooltip("Seconds the bullet stays stuck to a wall while fading out.")]
    [SerializeField] private float wallFadeTime = 5f;

    private const int MaxTrackedHits = 3;
    private const int SweepBufferSize = 8;
    private const float PierceDamageMultiplier = 0.5f;

    private Rigidbody2D body;
    private Collider2D projectileCollider;
    private readonly IDamageable[] hitTargets = new IDamageable[MaxTrackedHits];
    private readonly RaycastHit2D[] sweepHits = new RaycastHit2D[SweepBufferSize];
    private ContactFilter2D sweepFilter;
    private Vector2 lastPosition;
    private float sweepRadius = 0.05f;
    private float despawnTime;
    private int hitCount;
    private int hitsRemaining = 1;
    private bool launched;
    private bool spent;

    /// <summary>Damage rolled at fire time. Enemies read this on hit.</summary>
    public float Damage { get; private set; }

    /// <summary>Whether this shot rolled a critical hit when it was fired.</summary>
    public bool IsCritical { get; private set; }

    /// <summary>World units this shot pushes an enemy back.</summary>
    public float KnockbackDistance { get; private set; }

    /// <summary>Seconds the enemy push takes to decay.</summary>
    public float KnockbackDuration { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        projectileCollider = GetComponent<Collider2D>();
        sweepFilter = new ContactFilter2D { useTriggers = true };
        lastPosition = body.position;
        UpdateSweepRadius();
    }

    /// <summary>Initialize without knockback (kept for older call sites).</summary>
    public void Initialize(float finalDamage, float finalSpeed, float scaleMultiplier, bool isCritical = false)
    {
        Initialize(finalDamage, finalSpeed, scaleMultiplier, isCritical, 0f, 0f, 1);
    }

    /// <summary>
    /// Applies the charge-tier payload. Knockback travels with the hit so the
    /// receiver (EnemyBase) can stagger without knowing which weapon fired.
    /// maxHits = 1 destroys the bullet on the first enemy; higher values pierce.
    /// </summary>
    public void Initialize(float finalDamage, float finalSpeed, float scaleMultiplier,
        bool isCritical, float knockbackDistance, float knockbackDuration, int maxHits = 1)
    {
        Damage = finalDamage;
        IsCritical = isCritical;
        KnockbackDistance = Mathf.Max(0f, knockbackDistance);
        KnockbackDuration = Mathf.Max(0f, knockbackDuration);
        hitsRemaining = Mathf.Clamp(maxHits, 1, MaxTrackedHits);
        transform.localScale *= scaleMultiplier;
        UpdateSweepRadius();
        body.linearVelocity = transform.right * finalSpeed;
        lastPosition = body.position;
        launched = true;

        // A wall-stuck bullet fades for wallFadeTime, so the lifetime is a
        // countdown while flying instead of a delayed Destroy.
        despawnTime = Time.time + lifeTime;
    }

    /// <summary>
    /// Fast triggers can tunnel through an enemy between physics steps. Sweep
    /// the distance travelled since the last step and process every hit in order,
    /// so speed no longer changes whether a shot connects.
    /// </summary>
    private void FixedUpdate()
    {
        if (!launched || spent)
            return;

        if (Time.time >= despawnTime)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 current = body.position;
        Vector2 delta = current - lastPosition;
        float distance = delta.magnitude;

        if (distance > 0.0001f)
        {
            int count = Physics2D.CircleCast(
                lastPosition, sweepRadius, delta / distance, sweepFilter, sweepHits, distance);

            for (int i = 0; i < count; i++)
            {
                if (spent)
                    return;

                // centroid = where the circle sits on contact, i.e. flush to the surface.
                ProcessCollider(sweepHits[i].collider, sweepHits[i].centroid);
            }
        }

        lastPosition = current;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ProcessCollider(other, transform.position);
    }

    /// <summary>Applies one hit. Returns false once the bullet has stopped.</summary>
    private bool ProcessCollider(Collider2D other, Vector2 impactPoint)
    {
        if (spent || IsIgnored(other))
            return !spent;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        // A non-damageable collider is a wall/obstacle: stick to it and fade.
        if (damageable == null)
        {
            Stop(true, impactPoint);
            return false;
        }

        if (!damageable.IsAlive || WasAlreadyHit(damageable))
            return true;

        // hitCount was just incremented, so > 1 means this is a pierce, not the first target.
        float dealtDamage = hitCount > 1 ? Damage * PierceDamageMultiplier : Damage;
        DamageMode mode = IsCritical ? DamageMode.Critical : DamageMode.Default;

        if (damageable is IDamageableWithInfo detailed)
        {
            DamageInfo damage = new DamageInfo(
                dealtDamage, mode, GetImpactDirection(), KnockbackDistance, KnockbackDuration);

            detailed.TakeDamage(damage);
        }
        else
        {
            damageable.TakeDamage(dealtDamage);
        }

        hitsRemaining--;

        // A blocker (Tanker) absorbs the shot regardless of remaining pierces.
        if (damageable is IProjectileBlocker || hitsRemaining <= 0)
        {
            Stop();
            return false;
        }

        return true;
    }

    private bool IsIgnored(Collider2D other)
    {
        if (other == null || other == projectileCollider)
            return true;

        if (other.CompareTag("Player") ||
            other.GetComponentInParent<PlayerStats>() != null ||
            other.GetComponentInParent<PlayerHealth>() != null ||
            other.GetComponentInParent<Projectile>() != null ||
            other.GetComponentInParent<EnemyProjectile>() != null)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Ends the shot. Walls keep the bullet in place while it fades so the
    /// impact reads clearly; enemies remove it at once.
    /// </summary>
    private void Stop(bool fadeOnWall = false, Vector2 impactPoint = default)
    {
        spent = true;

        if (!fadeOnWall)
        {
            Destroy(gameObject);
            return;
        }

        // Rest flush against the wall instead of somewhere inside it.
        body.simulated = false;
        transform.position = impactPoint;
        body.linearVelocity = Vector2.zero;
        projectileCollider.enabled = false;
        StartCoroutine(FadeOut());
    }

    private System.Collections.IEnumerator FadeOut()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();

        for (float time = 0f; time < wallFadeTime; time += Time.deltaTime)
        {
            float alpha = 1f - time / wallFadeTime;

            foreach (SpriteRenderer sprite in renderers)
            {
                Color color = sprite.color;
                color.a = alpha;
                sprite.color = color;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void UpdateSweepRadius()
    {
        if (projectileCollider is CircleCollider2D circle)
        {
            float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            sweepRadius = Mathf.Max(0.01f, circle.radius * scale);
            return;
        }

        if (projectileCollider != null)
        {
            Bounds bounds = projectileCollider.bounds;
            sweepRadius = Mathf.Max(0.01f, Mathf.Min(bounds.extents.x, bounds.extents.y));
            return;
        }

        sweepRadius = 0.05f;
    }

    /// <summary>True when this enemy already took a hit from this bullet.</summary>
    private bool WasAlreadyHit(IDamageable target)
    {
        for (int i = 0; i < hitCount; i++)
        {
            if (ReferenceEquals(hitTargets[i], target))
                return true;
        }

        if (hitCount < hitTargets.Length)
            hitTargets[hitCount++] = target;

        return false;
    }

    /// <summary>
    /// Direction the bullet was actually travelling on impact. Using the
    /// velocity (instead of transform.right) keeps the push correct if the
    /// prefab does not rotate to its heading.
    /// </summary>
    private Vector2 GetImpactDirection()
    {
        Vector2 direction = body != null ? body.linearVelocity : Vector2.zero;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.right;
    }
}
