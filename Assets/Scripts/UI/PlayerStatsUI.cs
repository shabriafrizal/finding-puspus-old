using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Listens to a PlayerStats component and renders a text label and/or fill
/// bar. Mirrors PlayerHealthUI, but for the float-based roguelike health
/// pool. Scene-specific, so it lives in the HUD rather than [SYSTEMS].
/// </summary>
public class PlayerStatsUI : MonoBehaviour
{
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Image healthFill;
    [SerializeField] private string healthFormat = "HP: {0:0}/{1:0}";

    private void OnEnable()
    {
        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats>();

        if (playerStats == null)
            return;

        playerStats.OnHealthChanged += HandleHealthChanged;
        HandleHealthChanged(playerStats.CurrentHealth, playerStats.GetMaxHealth());
    }

    private void OnDisable()
    {
        if (playerStats != null)
            playerStats.OnHealthChanged -= HandleHealthChanged;
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (healthText != null)
            healthText.text = string.Format(healthFormat, current, max);

        if (healthFill != null)
            healthFill.fillAmount = max > 0f ? current / max : 0f;
    }
}
