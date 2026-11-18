using UnityEngine;

/// <summary>
/// Shared tuning data for one enemy archetype. Create one asset per enemy type
/// (Melee, Ranged, Tanker) and assign it on the concrete enemy component. All
/// gameplay code reads through the read-only properties, so the asset can be
/// edited in Play Mode and the next frame picks up the new values.
/// </summary>
[CreateAssetMenu(fileName = "NewEnemyStats", menuName = "Roguelike/Enemy Stats")]
public class EnemyStatsSO : ScriptableObject
{
    [Header("Health")]
    [Tooltip("Total health pool. Enemies are destroyed when this reaches zero.")]
    [Min(1f)]
    [SerializeField] private float maxHealth = 30f;

    [Header("Movement")]
    [Tooltip("World units per second while chasing. Tankers should be slower than melee.")]
    [Min(0f)]
    [SerializeField] private float moveSpeed = 2.5f;

    [Tooltip("Radius around the spawn point the enemy wanders inside while Idle. 0 keeps it stationary.")]
    [Min(0f)]
    [SerializeField] private float roamRadius = 2.5f;

    [Tooltip("Fraction of moveSpeed used while roaming. Keep this below 1 so idle enemies read as unhurried.")]
    [Range(0f, 1f)]
    [SerializeField] private float roamSpeedMultiplier = 0.45f;

    [Tooltip("Seconds to pause at each roam point before choosing the next one.")]
    [Min(0f)]
    [SerializeField] private float roamPause = 0.8f;

    [Header("Perception")]
    [Tooltip("Distance at which an idle enemy notices the player.")]
    [Min(0f)]
    [SerializeField] private float detectionRadius = 5.5f;

    [Tooltip("Distance at which an attacking enemy gives up and returns to Idle. " +
             "0 derives it from detectionRadius (1.6x) so the enemy does not lose interest instantly.")]
    [Min(0f)]
    [SerializeField] private float deaggroRadius = 0f;

    [Tooltip("Radius of the one-shot alert broadcast sent to nearby enemies when this enemy spots the player.")]
    [Min(0f)]
    [SerializeField] private float alertBroadcastRadius = 6.5f;

    [Header("Combat")]
    [Tooltip("Distance at which the enemy stops and attacks (melee reach or ranged firing range).")]
    [Min(0f)]
    [SerializeField] private float attackRange = 1.2f;

    [Tooltip("Damage applied per attack through IDamageable.")]
    [Min(0f)]
    [SerializeField] private float attackDamage = 8f;

    [Tooltip("Seconds between attacks. Keep this above a tanker's wind-up time.")]
    [Min(0.05f)]
    [SerializeField] private float attackCooldown = 1.2f;

    [Header("Knockback")]
    [Tooltip("Rigidbody2D mass. Heavy archetypes travel less when shot and shove lighter " +
             "enemies aside in collisions. Steering is mass-compensated, so this does not " +
             "make the enemy sluggish.")]
    [Min(0.05f)]
    [SerializeField] private float mass = 1f;

    [Tooltip("How much of an incoming push this archetype ignores. 0 = full knockback, 1 = immovable.")]
    [Range(0f, 1f)]
    [SerializeField] private float knockbackResistance = 0.2f;

    public float MaxHealth => maxHealth;
    public float MoveSpeed => moveSpeed;
    public float RoamRadius => roamRadius;
    public float RoamSpeedMultiplier => roamSpeedMultiplier;
    public float RoamPause => roamPause;
    public float DetectionRadius => detectionRadius;

    /// <summary>Chase give-up distance. Falls back to 1.6x <see cref="DetectionRadius"/> when unset.</summary>
    public float DeaggroRadius => deaggroRadius > 0f ? deaggroRadius : detectionRadius * 1.6f;

    public float AlertBroadcastRadius => alertBroadcastRadius;
    public float AttackRange => attackRange;
    public float AttackDamage => attackDamage;
    public float AttackCooldown => attackCooldown;
    public float Mass => mass;
    public float KnockbackResistance => knockbackResistance;

    /// <summary>
    /// Builds a tuning asset at runtime. Used by the final-boss spawner so the
    /// fight works without a hand-authored asset; a serialized asset remains
    /// the normal path for the placed enemy prefabs.
    /// </summary>
    public static EnemyStatsSO CreateRuntime(float maxHealth, float moveSpeed, float detectionRadius,
        float deaggroRadius, float attackRange, float attackDamage, float attackCooldown,
        float mass, float knockbackResistance)
    {
        EnemyStatsSO runtime = CreateInstance<EnemyStatsSO>();
        runtime.name = "BossStats (runtime)";
        runtime.maxHealth = Mathf.Max(1f, maxHealth);
        runtime.moveSpeed = Mathf.Max(0f, moveSpeed);
        runtime.roamRadius = 0f;
        runtime.roamSpeedMultiplier = 0f;
        runtime.roamPause = 0f;
        runtime.detectionRadius = Mathf.Max(0f, detectionRadius);
        runtime.deaggroRadius = Mathf.Max(0f, deaggroRadius);
        runtime.alertBroadcastRadius = 0f;
        runtime.attackRange = Mathf.Max(0f, attackRange);
        runtime.attackDamage = Mathf.Max(0f, attackDamage);
        runtime.attackCooldown = Mathf.Max(0.05f, attackCooldown);
        runtime.mass = Mathf.Max(0.05f, mass);
        runtime.knockbackResistance = Mathf.Clamp01(knockbackResistance);
        return runtime;
    }

    /// <summary>Keeps hand-edited assets inside sane bounds (Inspector validation).</summary>
    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        moveSpeed = Mathf.Max(0f, moveSpeed);
        roamRadius = Mathf.Max(0f, roamRadius);
        roamSpeedMultiplier = Mathf.Clamp01(roamSpeedMultiplier);
        roamPause = Mathf.Max(0f, roamPause);
        detectionRadius = Mathf.Max(0f, detectionRadius);
        deaggroRadius = Mathf.Max(0f, deaggroRadius);
        alertBroadcastRadius = Mathf.Max(0f, alertBroadcastRadius);
        attackRange = Mathf.Max(0f, attackRange);
        attackDamage = Mathf.Max(0f, attackDamage);
        attackCooldown = Mathf.Max(0.05f, attackCooldown);
        mass = Mathf.Max(0.05f, mass);
        knockbackResistance = Mathf.Clamp01(knockbackResistance);
    }
}
