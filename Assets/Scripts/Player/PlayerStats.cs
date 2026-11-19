using System;
using UnityEngine;

/// <summary>
/// Roguelike stat block for the top-down player. Holds the base stats, the
/// additive bonuses granted by stage upgrades, the float health pool, shield
/// charges and the active Multi Shot bullet count. Movement and shooting read
/// through the getters, so upgrades apply immediately.
///
/// Supported stats only: Max Health, Attack Damage, Move Speed, Bullet Speed,
/// Bullet Size, Crit Rate, Crit Damage. Bonuses stack additively on the base
/// value: base * (1 + sum of picked percentages). Crit Rate is the exception:
/// its bonus is flat chance points (base 10% + 5% per pick = 15%, 20%, ...).
/// </summary>
public class PlayerStats : MonoBehaviour, IDamageable, IDamageableWithInfo
{
    public event Action OnStatsUpdated;
    public event Action<float, float> OnHealthChanged; // currentHP, maxHP
    public event Action OnPlayerDied;
    public event Action OnShieldBlocked;

    [Header("Base Stats")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float baseAttackDamage = 10f;
    [SerializeField] private float baseMoveSpeed = 6f;
    [SerializeField] private float baseBulletSpeed = 12f;
    [SerializeField] private float baseBulletSize = 1f;
    [Range(0f, 1f)] [SerializeField] private float baseCritRate = 0.10f;
    [SerializeField] private float baseCritDamage = 1.5f;

    [Header("Damage")]
    [SerializeField] private float invulnerabilityDuration = 0.5f;

    [Header("Regeneration")]
    [SerializeField] private float regenAmount = 1f;
    [SerializeField] private float regenInterval = 5f;

    [Header("Kill Reward")]
    [Tooltip("Health restored by the pickup dropped for every enemy or training dummy killed.")]
    [SerializeField] private float healthPerKill = 10f;

    [Header("Audio")]
    [SerializeField] private AudioClip hurtSFX;
    [SerializeField] private AudioClip deathSFX;

    private readonly StatBlock bonuses = new StatBlock();
    private PlayerTopDownMovement movement;
    private PlayerVisualState visualState;
    private float invulnerableUntil;
    private float regenTimer;

    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;

    /// <summary>IDamageable contract used by enemy attacks and projectiles.</summary>
    public bool IsAlive => !IsDead;

    /// <summary>Runs still able to absorb a hit with Bubble Shield.</summary>
    public int ShieldCharges { get; private set; }

    /// <summary>Bullets fired per shot while Multi Shot is active (0 = inactive).</summary>
    public int MultiShotCount { get; private set; }

    private void Awake()
    {
        // The player is rebuilt for every level; the run carries its upgrades.
        RunState.ApplyBonuses(bonuses);

        movement = GetComponent<PlayerTopDownMovement>();
        CurrentHealth = GetMaxHealth();

        if (RunState.TryGetHealth(GetMaxHealth(), out float carriedHealth))
            CurrentHealth = carriedHealth;

        EnsureSkillSlots();
        EnsureVisualState();
    }

    /// <summary>
    /// Adds the debug color-state component when the prefab does not carry one.
    /// </summary>
    private void EnsureVisualState()
    {
        visualState = GetComponent<PlayerVisualState>();

        if (visualState == null)
            visualState = gameObject.AddComponent<PlayerVisualState>();
    }

    /// <summary>
    /// Kill rewards are global: enemies and training dummies raise the same
    /// event, so runtime-spawned targets (the boss) count without a scene scan.
    /// </summary>
    private void OnEnable()
    {
        KillEvents.EnemyKilled += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        KillEvents.EnemyKilled -= HandleEnemyKilled;
    }

    private void HandleEnemyKilled(Vector3 position)
    {
        // The reward is a pickup the player has to absorb, not an instant heal.
        HealthPickup.Spawn(position, healthPerKill, this);
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, GetMaxHealth());
    }

    /// <summary>
    /// Passive regen while injured: one heal per regenInterval. Time.deltaTime is 0
    /// during pauses, so the timer freezes with the game.
    /// </summary>
    private void Update()
    {
        if (IsDead)
            return;

        if (CurrentHealth >= GetMaxHealth())
        {
            regenTimer = 0f;
            return;
        }

        regenTimer += Time.deltaTime;

        if (regenTimer < Mathf.Max(0.01f, regenInterval))
            return;

        regenTimer = 0f;
        Heal(regenAmount);
    }

    /// <summary>
    /// Adds the skill slot controller at runtime when the prefab was not set up
    /// through the editor menu, so 1/2/3 work out of the box.
    /// </summary>
    private void EnsureSkillSlots()
    {
        if (GetComponent<SkillSlotController>() == null)
            gameObject.AddComponent<SkillSlotController>();
    }

    /// <summary>Applies a stat upgrade. Stat bonuses stack additively on the base value.</summary>
    public void ApplyUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null)
            return;

        if (upgrade.category != UpgradeCategory.Stat)
            return; // Active skills are equipped/upgraded by StageUpgradeUI.

        float oldMaxHealth = GetMaxHealth();
        bonuses.AddBonus(upgrade.statType, upgrade.percentBonus);
        RunState.CaptureBonuses(bonuses);

        // A Max Health boost also heals the gained amount immediately.
        if (upgrade.statType == StatType.MaxHealth)
        {
            CurrentHealth += GetMaxHealth() - oldMaxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, GetMaxHealth());
        }

        OnStatsUpdated?.Invoke();
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(new DamageInfo(amount, DamageMode.Default));
    }

    public void TakeDamage(DamageInfo damage)
    {
        float amount = damage.Amount;

        if (amount <= 0f || IsDead)
            return;

        if (Time.time < invulnerableUntil)
            return;

        // Bubble Shield covers one hit per charge, then breaks.
        if (ShieldCharges > 0)
        {
            ShieldCharges--;
            OnShieldBlocked?.Invoke();
            return;
        }

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        invulnerableUntil = Time.time + invulnerabilityDuration;
        OnHealthChanged?.Invoke(CurrentHealth, GetMaxHealth());

        if (visualState != null)
            visualState.Flash();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(hurtSFX);

        if (IsDead)
        {
            Die();
            return;
        }

        // Hit knockback: the payload's distance is already scaled by the damage.
        if (damage.HasKnockback && movement != null)
            movement.ApplyKnockback(damage.KnockbackDirection, damage.KnockbackDistance, damage.KnockbackDuration);
    }

    /// <summary>
    /// Pays a health cost (e.g. firing a quill). Bypasses i-frames and Bubble
    /// Shield, and refuses a cost that would leave the player at 0 HP.
    /// </summary>
    public bool TrySpendHealth(float amount)
    {
        if (amount <= 0f)
            return true;

        if (IsDead || CurrentHealth <= amount)
            return false;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, GetMaxHealth());
        return true;
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        CurrentHealth = Mathf.Min(GetMaxHealth(), CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, GetMaxHealth());
    }

    public void ResetHealth()
    {
        CurrentHealth = GetMaxHealth();
        invulnerableUntil = 0f;
        ShieldCharges = 0;
        MultiShotCount = 0;
        OnHealthChanged?.Invoke(CurrentHealth, GetMaxHealth());
    }

    public void SetShieldCharges(int charges)
    {
        ShieldCharges = Mathf.Max(0, charges);
    }

    public void SetMultiShotCount(int bullets)
    {
        MultiShotCount = Mathf.Max(0, bullets);
    }

    private void Die()
    {
        OnPlayerDied?.Invoke();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(deathSFX);

        if (GameManager.Instance != null)
            GameManager.Instance.TriggerGameOver();
    }

    // Dynamic stat getters: base value x additive upgrade bonus (Crit Rate adds flat).
    public float GetMaxHealth() => baseMaxHealth * bonuses.GetMultiplier(StatType.MaxHealth);
    public float GetAttackDamage() => baseAttackDamage * bonuses.GetMultiplier(StatType.AttackDamage);
    public float GetMoveSpeed() => baseMoveSpeed * bonuses.GetMultiplier(StatType.MoveSpeed);
    public float GetBulletSpeed() => baseBulletSpeed * bonuses.GetMultiplier(StatType.BulletSpeed);
    public float GetBulletSize() => baseBulletSize * bonuses.GetMultiplier(StatType.BulletSize);
    public float GetCritChance() => Mathf.Clamp01(baseCritRate + bonuses.GetBonus(StatType.CritRate));
    public float GetCritDamage() => baseCritDamage * bonuses.GetMultiplier(StatType.CritDamage);
}
