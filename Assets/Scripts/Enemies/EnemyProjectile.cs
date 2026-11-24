using UnityEngine;

/// <summary>
/// Lightweight enemy bullet. Straight-line Rigidbody2D movement, a hard
/// lifetime and a single IDamageable hit. Walls stop the bullet and leave it
/// fading in place. The shooter is ignored via Physics2D.IgnoreCollision and
/// by checking the owner hierarchy, so ranged enemies cannot shoot themselves
/// or their allies.
///
/// Setup: SpriteRenderer + Rigidbody2D (dynamic, gravity 0) + CircleCollider2D
/// marked Is Trigger + this component. Assign hitMask = Player | Obstacle.
///
/// Collision is swept each physics step so high projectile speeds (the 3x
/// multiplier on EnemyRanged) cannot tunnel through the player.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Projectile")]
    [Tooltip("Used when Initialize is called with a lifetime of zero.")]
    [Min(0.1f)]
    [SerializeField] private float defaultLifetime = 4f;

    [Tooltip("Seconds the bullet stays stuck to a wall while fading out.")]
    [SerializeField] private float wallFadeTime = 5f;

    [Tooltip("Layers this bullet may hit. The player is always accepted; this mask filters walls/other colliders.")]
    [SerializeField] private LayerMask hitMask;

    [Tooltip("Optional visual spawned at the impact point (it should clean itself up).")]
    [SerializeField] private GameObject impactEffect;

    [SerializeField] private bool rotateToDirection = true;

    private const float DamageKnockbackPerUnit = 0.24f;
    private const float DamageKnockbackDuration = 0.15f;
    private const int SweepBufferSize = 8;

    private Rigidbody2D body;
    private Collider2D projectileCollider;
    private readonly RaycastHit2D[] sweepHits = new RaycastHit2D[SweepBufferSize];
    private ContactFilter2D sweepFilter;
    private GameObject owner;
    private Vector2 lastPosition;
    private float sweepRadius = 0.05f;
    private float damage;
    private float despawnTime;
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

        sweepFilter = new ContactFilter2D { useTriggers = true };
        lastPosition = body != null ? body.position : (Vector2)transform.position;
        UpdateSweepRadius();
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

        lastPosition = body != null ? body.position : (Vector2)transform.position;
        UpdateSweepRadius();

        float finalLifetime = lifetime > 0f ? lifetime : defaultLifetime;

        // A wall-stuck bullet fades for wallFadeTime, so the lifetime is a
        // countdown while flying instead of a delayed Destroy.
        despawnTime = Time.time + Mathf.Max(0.1f, finalLifetime);
    }

    /// <summary>
    /// Covers the distance travelled since the last step so a fast bullet cannot
    /// pass through the player between trigger callbacks.
    /// </summary>
    private void FixedUpdate()
    {
        if (!launched || consumed)
            return;

        if (Time.time >= despawnTime)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 current = body != null ? body.position : (Vector2)transform.position;
        Vector2 delta = current - lastPosition;
        float distance = delta.magnitude;

        if (distance > 0.0001f)
        {
            int count = Physics2D.CircleCast(
                lastPosition, sweepRadius, delta / distance, sweepFilter, sweepHits, distance);

            for (int i = 0; i < count && !consumed; i++)
                HandleHit(sweepHits[i].collider, sweepHits[i].centroid);
        }

        lastPosition = current;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other, transform.position);
    }

    private void HandleHit(Collider2D other, Vector2 impactPoint)
    {
        if (!launched || consumed || other == null || other == projectileCollider)
            return;

        // Never damage the shooter or anything parented under it.
        if (owner != null && (other.gameObject == owner || other.transform.IsChildOf(owner.transform)))
            return;

        // Friendly fire off: skip enemy bodies, other enemy bullets and player bullets.
        if (other.GetComponentInParent<EnemyBase>() != null ||
            other.GetComponentInParent<EnemyProjectile>() != null ||
            other.GetComponentInParent<Projectile>() != null)
            return;

        bool isPlayer = other.GetComponentInParent<PlayerStats>() != null ||
                        other.GetComponentInParent<PlayerHealth>() != null;

        // Always accept the player, even if its collider sits on a layer the
        // prefab mask does not list. Non-player colliders still respect the mask.
        int otherLayer = 1 << other.gameObject.layer;

        if (!isPlayer && hitMask.value != 0 && (hitMask.value & otherLayer) == 0)
            return;

        // One hit only: multiple colliders on the target (or several trigger
        // callbacks in the same physics step) must not apply damage twice.
        consumed = true;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        if (damageable != null && damageable.IsAlive)
        {
            Vector2 push = body != null && body.linearVelocity.sqrMagnitude > 0.0001f
                ? body.linearVelocity.normalized
                : (Vector2)transform.right;

            if (damageable is IDamageableWithInfo detailed)
                detailed.TakeDamage(new DamageInfo(
                    damage, DamageMode.Default, push,
                    damage * DamageKnockbackPerUnit, DamageKnockbackDuration));
            else
                damageable.TakeDamage(damage);
        }

        if (impactEffect != null)
            Instantiate(impactEffect, transform.position, Quaternion.identity);

        // Walls keep the bullet stuck in place while it fades; a target removes it at once.
        if (damageable == null)
            StickAndFade(impactPoint);
        else
            Destroy(gameObject);
    }

    /// <summary>
    /// Ends a wall hit visually: the bullet rests flush on the surface and fades
    /// out instead of popping away on the same frame it lands.
    /// </summary>
    private void StickAndFade(Vector2 impactPoint)
    {
        if (body != null)
        {
            body.simulated = false;
            body.linearVelocity = Vector2.zero;
        }

        transform.position = impactPoint;

        if (projectileCollider != null)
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
}
