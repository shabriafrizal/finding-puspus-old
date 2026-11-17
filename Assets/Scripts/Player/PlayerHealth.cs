using System;
using UnityEngine;

/// <summary>
/// Example event-driven player component. Other systems listen to
/// OnHealthChanged / OnPlayerDied instead of polling this object.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public static event Action<int, int> OnHealthChanged;
    public static event Action OnPlayerDied;

    [Header("Health")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float invulnerabilityDuration = 0.6f;

    [Header("Audio")]
    [SerializeField] private AudioClip hurtSFX;
    [SerializeField] private AudioClip deathSFX;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0;

    private float invulnerableUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnHealthChanged = null;
        OnPlayerDied = null;
    }

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead)
            return;

        if (Time.time < invulnerableUntil)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        invulnerableUntil = Time.time + invulnerabilityDuration;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(hurtSFX);

        if (CurrentHealth == 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead)
            return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        invulnerableUntil = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Die()
    {
        OnPlayerDied?.Invoke();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(deathSFX);

        if (GameManager.Instance != null)
            GameManager.Instance.TriggerGameOver();
    }
}
