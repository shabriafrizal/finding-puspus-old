using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Listens to PlayerHealth events and renders a text label and/or fill bar.
/// Scene-specific, so it lives in the HUD rather than [SYSTEMS].
/// </summary>
public class PlayerHealthUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Image healthFill;
    [SerializeField] private string healthFormat = "HP: {0}/{1}";

    private void OnEnable()
    {
        PlayerHealth.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        PlayerHealth.OnHealthChanged -= HandleHealthChanged;
    }

    private void Start()
    {
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();

        if (playerHealth != null)
            HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }

    private void HandleHealthChanged(int current, int max)
    {
        if (healthText != null)
            healthText.text = string.Format(healthFormat, current, max);

        if (healthFill != null)
            healthFill.fillAmount = max > 0 ? (float)current / max : 0f;
    }
}
