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

    [Header("Hit Feedback")]
    [Tooltip("Tint blended in when the dummy takes a hit.")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.25f, 0.2f);

    [Tooltip("How long the hit tint takes to fade back to the health color.")]
    [Min(0f)]
    [SerializeField] private float hitFlashDuration = 0.1f;

    [Tooltip("Peak scale of the hit pop on the visual. 1 = no pop.")]
    [Min(1f)]
    [SerializeField] private float hitScale = 1.15f;

    [Tooltip("Peak tilt, in degrees, of the hit wobble.")]
    [SerializeField] private float hitTiltAngle = 12f;

    [Min(0f)]
    [SerializeField] private float hitAnimationDuration = 0.15f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsAlive => CurrentHealth > 0f;

    private Vector3 visualBaseScale = Vector3.one;
    private Quaternion visualBaseRotation = Quaternion.identity;
    private float hitFlashTimeRemaining;
    private float hitAnimationTimeRemaining;
    private float tiltDirection = 1f;

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (body == null)
            body = GetComponentInChildren<SpriteRenderer>();

        if (body != null)
        {
            visualBaseScale = body.transform.localScale;
            visualBaseRotation = body.transform.localRotation;

            // Dummies share the character order band so they overlap the player
            // and enemies the same way.
            SpriteYSorter.Attach(body, transform, SpriteYSorter.CharacterBaseOrder);
        }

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
        PlayHitFeedback(damage);
        UpdateVisual();
        Damaged?.Invoke(this, CurrentHealth, maxHealth);

        if (showDamageText)
            FloatingDamageTextSystem.Spawn(GetDamageTextPosition(), damage);

        if (IsAlive)
            return;

        Killed?.Invoke(this);

        Vector3 deathPosition = body != null ? body.bounds.center : transform.position;
        KillEvents.RaiseEnemyKilled(deathPosition);
        HitParticles.SmokeBurst(deathPosition);
        HitParticles.SoulEscape(deathPosition);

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

    /// <summary>Starts the red blink and the scale/tilt reaction for one hit.</summary>
    private void PlayHitFeedback(DamageInfo damage)
    {
        hitFlashTimeRemaining = hitFlashDuration;
        hitAnimationTimeRemaining = hitAnimationDuration;

        // Tilt away from the push; otherwise alternate sides so repeat hits read differently.
        tiltDirection = damage.HasKnockback && Mathf.Abs(damage.KnockbackDirection.x) > 0.01f
            ? -Mathf.Sign(damage.KnockbackDirection.x)
            : -tiltDirection;
    }

    private void Update()
    {
        // Keeps running while the dummy is dying so the reaction always lands back on the base pose.
        UpdateHitFeedback(Time.deltaTime);
    }

    private void UpdateHitFeedback(float deltaTime)
    {
        if (body == null)
            return;

        if (hitFlashTimeRemaining > 0f)
        {
            hitFlashTimeRemaining = Mathf.Max(0f, hitFlashTimeRemaining - deltaTime);
            UpdateVisual();
        }

        if (hitAnimationTimeRemaining <= 0f)
            return;

        hitAnimationTimeRemaining = Mathf.Max(0f, hitAnimationTimeRemaining - deltaTime);

        float progress = 1f - hitAnimationTimeRemaining / Mathf.Max(0.01f, hitAnimationDuration);

        // Sin(0..pi) rises to the peak and lands exactly back on the base pose.
        float pulse = Mathf.Sin(progress * Mathf.PI);
        body.transform.localScale = visualBaseScale * (1f + (hitScale - 1f) * pulse);
        body.transform.localRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, hitTiltAngle * tiltDirection * pulse);
    }

    private void UpdateVisual()
    {
        if (body == null)
            return;

        float ratio = maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
        Color healthColor = Color.Lerp(deadColor, healthyColor, ratio);
        float flash = hitFlashDuration > 0f ? hitFlashTimeRemaining / hitFlashDuration : 0f;
        body.color = Color.Lerp(healthColor, hitFlashColor, Mathf.Clamp01(flash));
    }
}
