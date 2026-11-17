using UnityEngine;

/// <summary>
/// Lightweight enemy bullet. Straight-line Rigidbody2D movement, a hard
/// lifetime and a single IDamageable hit. The shooter is ignored via
/// Physics2D.IgnoreCollision and by checking the owner hierarchy, so ranged
/// enemies cannot shoot themselves or their allies.
///
/// Setup: SpriteRenderer + Rigidbody2D (dynamic, gravity 0) + CircleCollider2D
/// marked Is Trigger + this component. Assign hitMask = Player | Obstacle.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Projectile")]
    [Tooltip("Used when Initialize is called with a lifetime of zero.")]
    [Min(0.1f)]
    [SerializeField] private float defaultLifetime = 4f;

    [Tooltip("Layers this bullet may hit. Empty = every layer except enemies and other bullets.")]
    [SerializeField] private LayerMask hitMask;

    [Tooltip("Optional visual spawned at the impact point (it should clean itself up).")]
    [SerializeField] private GameObject impactEffect;

    [SerializeField] private bool rotateToDirection = true;

    private Rigidbody2D body;
    private Collider2D projectileCollider;
    private GameObject owner;
    private float damage;
    private bool launched;
    private bool consumed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();

        if (projectileCollider == null)
        {
            projectileCollider = gameObject.AddComponent<CircleCollider2D>();
            projectileCollider.isTrigger = true;
            Debug.LogWarning($"{name}: EnemyProjectile had no Collider2D; added a trigger CircleCollider2D.", this);
        }

        if (body != null)
        {
            body.gravityScale = 0f;
            body.linearDamping = 0f;
            body.angularVelocity = 0f;

            if (body.bodyType == RigidbodyType2D.Dynamic)
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
    }

    private void Start()
    {
        // Safety net for a projectile dropped into the scene without firing.
        if (!launched)
            Destroy(gameObject, Mathf.Max(0.1f, defaultLifetime));
    }

    /// <summary>
    /// Called by <see cref="EnemyRanged"/> immediately after Instantiate.
    /// </summary>
    /// <param name="amount">Damage applied through IDamageable.</param>
    /// <param name="direction">Normalized travel direction.</param>
    /// <param name="speed">World units per second.</param>
    /// <param name="lifetime">Seconds before despawn; zero uses defaultLifetime.</param>
    /// <param name="shooter">Owner whose colliders are ignored.</param>
    /// <param name="layers">Layers the bullet is allowed to hit; zero keeps the prefab mask.</param>
    public void Initialize(float amount, Vector2 direction, float speed, float lifetime,
        GameObject shooter, LayerMask layers)
    {
        damage = Mathf.Max(0f, amount);
        owner = shooter;

        // A zero mask means "keep the prefab's serialized mask" so a ranged
        // enemy with no override does not accidentally hit every layer.
        if (layers.value != 0)
            hitMask = layers;
        launched = true;

        if (direction.sqrMagnitude > 0.0001f)
        {
            direction.Normalize();

            if (rotateToDirection)
                transform.right = direction;

            if (body != null)
                body.linearVelocity = direction * Mathf.Max(0f, speed);
        }

        if (projectileCollider != null && shooter != null)
        {
            // Ignore every collider on the shooter, including child colliders.
            Collider2D[] shooterColliders = shooter.GetComponentsInChildren<Collider2D>();
            foreach (Collider2D shooterCollider in shooterColliders)
            {
                if (shooterCollider != null && shooterCollider != projectileCollider)
                    Physics2D.IgnoreCollision(projectileCollider, shooterCollider);
            }
        }

        float finalLifetime = lifetime > 0f ? lifetime : defaultLifetime;
        Destroy(gameObject, Mathf.Max(0.1f, finalLifetime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!launched || consumed || other == null)
            return;

        // Never damage the shooter or anything parented under it.
        if (owner != null && (other.gameObject == owner || other.transform.IsChildOf(owner.transform)))
            return;

        // Friendly fire off: skip enemy bodies and other enemy bullets.
        if (other.GetComponentInParent<EnemyBase>() != null ||
            other.GetComponentInParent<EnemyProjectile>() != null)
            return;

        int otherLayer = 1 << other.gameObject.layer;
        if (hitMask.value != 0 && (hitMask.value & otherLayer) == 0)
            return;

        // One hit only: multiple colliders on the target (or several trigger
        // callbacks in the same physics step) must not apply damage twice.
        consumed = true;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null && damageable.IsAlive)
        {
            if (damageable is IDamageableWithInfo detailed)
                detailed.TakeDamage(new DamageInfo(damage, DamageMode.Default));
            else
                damageable.TakeDamage(damage);
        }

        if (impactEffect != null)
            Instantiate(impactEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
