using System;
using UnityEngine;

/// <summary>
/// Simple destructible target used by the roguelike test arena. It implements
/// IDamageable so Projectile can apply damage without knowing about enemies,
/// and IDamageableWithInfo so critical hits can be presented differently.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TrainingDummy : MonoBehaviour, IDamageable, IDamageableWithInfo
{
    /// <summary>Raised after damage is applied: (dummy, currentHealth, maxHealth).</summary>
    public event Action<TrainingDummy, float, float> Damaged;

    public event Action<TrainingDummy> Killed;

    [SerializeField] private float maxHealth = 25f;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Color healthyColor = new Color(0.85f, 0.30f, 0.35f, 1f);
    [SerializeField] private Color deadColor = new Color(0.20f, 0.20f, 0.25f, 1f);
    [Tooltip("Creates a floating EnemyHealthBarUI above this dummy if one is not already present.")]
    [SerializeField] private bool showHealthBar = true;

    [Header("Damage Text")]
    [SerializeField] private bool showDamageText = true;
    [SerializeField] private Vector3 damageTextOffset = new Vector3(0f, 0.15f, 0f);

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsAlive => CurrentHealth > 0f;

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (body == null)
            body = GetComponentInChildren<SpriteRenderer>();

        UpdateVisual();

        // Generated levels already contain a bar; this fallback keeps older
        // scenes (and hand-placed dummies) working at runtime.
        if (showHealthBar && GetComponentInChildren<EnemyHealthBarUI>(true) == null)
            EnemyHealthBarUI.CreateWorldSpace(this);
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(new DamageInfo(amount, DamageMode.Default));
    }

    public void TakeDamage(DamageInfo damage)
    {
        if (damage.Amount <= 0f || !IsAlive)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage.Amount);
        UpdateVisual();
        Damaged?.Invoke(this, CurrentHealth, maxHealth);

        if (showDamageText)
            FloatingDamageTextSystem.Spawn(GetDamageTextPosition(), damage);

        if (IsAlive)
            return;

        Killed?.Invoke(this);

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;

        Destroy(gameObject, 0.2f);
    }

    private Vector3 GetDamageTextPosition()
    {
        Collider2D collider = GetComponent<Collider2D>();
        if (collider == null)
            return transform.position + Vector3.up * 0.5f + damageTextOffset;

        Bounds bounds = collider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y, transform.position.z) + damageTextOffset;
    }

    private void UpdateVisual()
    {
        if (body == null)
            return;

        float ratio = maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
        body.color = Color.Lerp(deadColor, healthyColor, ratio);
    }
}
