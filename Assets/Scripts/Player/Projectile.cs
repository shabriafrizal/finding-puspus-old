using UnityEngine;

/// <summary>
/// Straight-flying bullet spawned by PlayerChargeShooter. Initialize() sets
/// the damage, speed, size and knockback for the charge tier. The projectile
/// ignores the player, destroys itself on the first thing it touches, and
/// despawns after a lifetime. The prefab needs a trigger Collider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float lifeTime = 3f;

    private Rigidbody2D body;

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
    }

    /// <summary>Initialize without knockback (kept for older call sites).</summary>
    public void Initialize(float finalDamage, float finalSpeed, float scaleMultiplier, bool isCritical = false)
    {
        Initialize(finalDamage, finalSpeed, scaleMultiplier, isCritical, 0f, 0f);
    }

    /// <summary>
    /// Applies the charge-tier payload. Knockback travels with the hit so the
    /// receiver (EnemyBase) can stagger without knowing which weapon fired.
    /// </summary>
    public void Initialize(float finalDamage, float finalSpeed, float scaleMultiplier,
        bool isCritical, float knockbackDistance, float knockbackDuration)
    {
        Damage = finalDamage;
        IsCritical = isCritical;
        KnockbackDistance = Mathf.Max(0f, knockbackDistance);
        KnockbackDuration = Mathf.Max(0f, knockbackDuration);
        transform.localScale *= scaleMultiplier;
        body.linearVelocity = transform.right * finalSpeed;
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Never hit the shooter or another projectile. Multi Shot spawns all
        // bullets on the same fire point, so without this they destroy each
        // other on the first physics step.
        if (other.CompareTag("Player") ||
            other.GetComponentInParent<PlayerStats>() != null ||
            other.GetComponentInParent<PlayerHealth>() != null ||
            other.GetComponentInParent<Projectile>() != null)
        {
            return;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null && damageable.IsAlive)
        {
            DamageMode mode = IsCritical ? DamageMode.Critical : DamageMode.Default;

            if (damageable is IDamageableWithInfo detailed)
            {
                DamageInfo damage = new DamageInfo(
                    Damage, mode, GetImpactDirection(), KnockbackDistance, KnockbackDuration);

                detailed.TakeDamage(damage);
            }
            else
            {
                damageable.TakeDamage(Damage);
            }
        }

        Destroy(gameObject);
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
