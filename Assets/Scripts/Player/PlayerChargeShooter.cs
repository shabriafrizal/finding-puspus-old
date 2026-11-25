using System;
using UnityEngine;

public enum ChargeTier { None, Low, Medium, High }

/// <summary>
/// Hold the attack button (LMB) to charge a shot, release to fire toward the
/// mouse cursor. Longer holds climb three tiers: stronger and faster bullets,
/// but the player is slowed more while holding and kicked back harder by
/// recoil. Damage and speed are read from PlayerStats so upgrades apply
/// immediately.
///
/// The player is the hedgehog: every shot throws one of her quills. Quills are
/// free by default (quillHealthCost = 0); raising the field makes each shot
/// spend that much HP, win or miss. A shot that would drop her to 0 HP is
/// refused, so her own quills can never kill her.
/// </summary>
[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerTopDownMovement))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerChargeShooter : MonoBehaviour
{
    public event Action<ChargeTier, float> OnChargeProgress; // tier, 0..1 progress
    public event Action OnFired;
    public event Action<int, int> OnAmmoChanged; // current, magazine size

    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Projectile projectilePrefab;

    [Header("Multi Shot")]
    [SerializeField] private float multiShotSpread = 12f; // Total fan angle in degrees.

    [Header("Charge Tier Hold Times (Seconds)")]
    [SerializeField] private float mediumTierTime = 0.5f;
    [SerializeField] private float highTierTime = 1.2f;

    [Header("Tier Multipliers (Low / Medium / High)")]
    [SerializeField] private float[] damageMultipliers = { 1.0f, 1.5f, 2.5f };
    [SerializeField] private float[] bulletSpeedMultipliers = { 1.0f, 1.3f, 1.8f };
    [SerializeField] private float[] playerMoveSpeedMultipliers = { 1.0f, 0.7f, 0.4f }; // High = slowest player.

    [Header("Shot Recoil (Low / Medium / High)")]
    [Tooltip("How far the player is pushed backward per shot, in world units.")]
    [SerializeField] private float[] knockbackDistances = { 0.25f, 0.55f, 1.0f };
    [Tooltip("Time the backward push takes to fade out, in seconds.")]
    [SerializeField] private float knockbackDuration = 0.12f;

    [Header("Enemy Knockback (Low / Medium / High)")]
    [Tooltip("World units each hit pushes the enemy away, per charge tier. " +
             "Light shots barely nudge; heavy shots shove enemies off their feet.")]
    [SerializeField] private float[] enemyKnockbackDistances = { 0.25f, 0.7f, 1.4f };
    [Tooltip("Seconds the enemy push takes to fade out. Shorter reads as a snappier impact.")]
    [Min(0.01f)]
    [SerializeField] private float enemyKnockbackDuration = 0.14f;

    [Header("Quill Cost")]
    [Tooltip("Health the hedgehog spends on every shot, win or miss. 0 = quills are free.")]
    [Min(0f)]
    [SerializeField] private float quillHealthCost = 0f;

    [Header("Ammo & Reload")]
    [Tooltip("Bullets per magazine. 1 = fire once, then the automatic reload starts.")]
    [Min(1)]
    [SerializeField] private int magazineSize = 1;

    [Tooltip("Seconds the automatic reload takes.")]
    [Min(0.1f)]
    [SerializeField] private float reloadDuration = 2f;

    [Tooltip("Movement speed multiplier while the magazine refills.")]
    [Range(0f, 1f)]
    [SerializeField] private float reloadMoveSpeedMultiplier = 0.5f;

    private PlayerStats stats;
    private PlayerTopDownMovement movement;
    private PlayerInputReader input;
    private float holdTimer;
    private bool isCharging;
    private ChargeTier currentTier = ChargeTier.None;
    private int ammo;
    private float reloadRemaining;

    public ChargeTier CurrentTier => currentTier;
    public bool IsCharging => isCharging;
    public float ChargeProgress => highTierTime > 0f ? Mathf.Clamp01(holdTimer / highTierTime) : 0f;

    public int Ammo => ammo;
    public int MagazineSize => Mathf.Max(1, magazineSize);
    public bool IsReloading => reloadRemaining > 0f;
    public float ReloadProgress => reloadDuration > 0f ? Mathf.Clamp01(1f - reloadRemaining / reloadDuration) : 1f;

    private bool CanPayQuillCost => quillHealthCost <= 0f || stats.CurrentHealth > quillHealthCost;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        movement = GetComponent<PlayerTopDownMovement>();
        input = GetComponent<PlayerInputReader>();
        ammo = MagazineSize;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || stats.IsDead)
            return;

        // Losing health mid-charge (or already being too low) cancels the shot.
        if (isCharging && !CanPayQuillCost)
            ResetCharge();

        // Automatic reload: movement stays free, charging is locked.
        if (reloadRemaining > 0f)
        {
            reloadRemaining = Mathf.Max(0f, reloadRemaining - Time.deltaTime);

            if (reloadRemaining <= 0f)
                FinishReload();

            return;
        }

        if (ammo <= 0)
        {
            StartReload();
            return;
        }

        // Start holding the attack button.
        if (input.AttackPressed && CanPayQuillCost)
        {
            isCharging = true;
            holdTimer = 0f;
            UpdateTier(ChargeTier.Low);
        }

        // Holding the attack button.
        if (isCharging && input.AttackHeld)
        {
            holdTimer += Time.deltaTime;

            if (holdTimer >= highTierTime && currentTier != ChargeTier.High)
                UpdateTier(ChargeTier.High);
            else if (holdTimer >= mediumTierTime && holdTimer < highTierTime && currentTier != ChargeTier.Medium)
                UpdateTier(ChargeTier.Medium);

            OnChargeProgress?.Invoke(currentTier, ChargeProgress);
        }

        // Release to fire.
        if (isCharging && input.AttackReleased)
        {
            FireProjectile(currentTier);
            ResetCharge();
        }
        else if (isCharging && !input.AttackHeld)
        {
            // Focus was lost mid-charge; release the shot instead of leaving
            // the player permanently slowed.
            FireProjectile(currentTier);
            ResetCharge();
        }
    }

    private void OnDisable()
    {
        if (isCharging)
            ResetCharge();
    }

    private void UpdateTier(ChargeTier newTier)
    {
        currentTier = newTier;
        int tierIndex = Mathf.Clamp((int)newTier - 1, 0, 2);

        float moveMultiplier = GetTierValue(playerMoveSpeedMultipliers, tierIndex, 1f);
        movement.SetChargeSpeedMultiplier(moveMultiplier);
    }

    private void FireProjectile(ChargeTier tier)
    {
        if (projectilePrefab == null || firePoint == null || ammo <= 0)
            return;

        // The quill is part of her: pay the health cost before spawning bullets.
        if (!stats.TrySpendHealth(quillHealthCost))
            return;

        int tierIndex = Mathf.Clamp((int)tier - 1, 0, 2);
        int maxHits = tier == ChargeTier.High ? 3 : 1;

        float baseDamage = stats.GetAttackDamage() * GetTierValue(damageMultipliers, tierIndex, 1f);
        float finalBulletSpeed = stats.GetBulletSpeed() * GetTierValue(bulletSpeedMultipliers, tierIndex, 1f);
        float bulletScale = (1f + tierIndex * 0.3f) * stats.GetBulletSize(); // Medium/High bullets are visually larger.

        int bulletCount = Mathf.Max(1, stats.MultiShotCount);
        for (int i = 0; i < bulletCount; i++)
        {
            float t = bulletCount > 1 ? i / (float)(bulletCount - 1) : 0.5f;
            float angle = Mathf.Lerp(-multiShotSpread * 0.5f, multiShotSpread * 0.5f, t);

            float finalDamage = baseDamage;
            bool isCritical = UnityEngine.Random.value < stats.GetCritChance();
            if (isCritical)
                finalDamage *= stats.GetCritDamage();

            Quaternion rotation = firePoint.rotation * Quaternion.Euler(0f, 0f, angle);
            Projectile bullet = Instantiate(projectilePrefab, firePoint.position, rotation);
            bullet.Initialize(
                finalDamage,
                finalBulletSpeed,
                bulletScale,
                isCritical,
                GetTierValue(enemyKnockbackDistances, tierIndex, 0f),
                enemyKnockbackDuration,
                maxHits);
        }

        // Kick the player backward once per shot (not per bullet). Stronger
        // tiers shove harder along the recoil direction, opposite the aim.
        float knockbackDistance = GetTierValue(knockbackDistances, tierIndex, 0f);
        if (knockbackDistance > 0f && movement != null)
            movement.ApplyKnockback(-movement.AimDirection, knockbackDistance, knockbackDuration);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioNames.Player_Attack);

        ammo = Mathf.Max(0, ammo - 1);
        OnAmmoChanged?.Invoke(ammo, MagazineSize);
        OnFired?.Invoke();

        if (ammo <= 0)
            StartReload();
    }

    private void StartReload()
    {
        if (reloadRemaining > 0f)
            return;

        reloadRemaining = Mathf.Max(0.1f, reloadDuration);
        movement.SetChargeSpeedMultiplier(reloadMoveSpeedMultiplier);
        OnAmmoChanged?.Invoke(ammo, MagazineSize);
    }

    private void FinishReload()
    {
        reloadRemaining = 0f;
        ammo = MagazineSize;
        movement.SetChargeSpeedMultiplier(1f);
        OnAmmoChanged?.Invoke(ammo, MagazineSize);
    }

    private static float GetTierValue(float[] values, int index, float fallback)
    {
        if (values == null || values.Length == 0)
            return fallback;

        return values[Mathf.Clamp(index, 0, values.Length - 1)];
    }

    private void ResetCharge()
    {
        isCharging = false;
        holdTimer = 0f;
        currentTier = ChargeTier.None;

        if (movement != null)
            movement.SetChargeSpeedMultiplier(IsReloading ? reloadMoveSpeedMultiplier : 1f);

        OnChargeProgress?.Invoke(ChargeTier.None, 0f);
    }
}
