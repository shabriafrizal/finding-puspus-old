using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Turns PlayerChargeShooter.OnChargeProgress into a simple coloured bar.
/// </summary>
public class ChargeBarUI : MonoBehaviour
{
    [SerializeField] private PlayerChargeShooter shooter;
    [SerializeField] private Image fill;

    [Header("Tier Colors")]
    [SerializeField] private Color lowColor = new Color(1f, 0.95f, 0.40f, 1f);
    [SerializeField] private Color mediumColor = new Color(1f, 0.60f, 0.20f, 1f);
    [SerializeField] private Color highColor = new Color(1f, 0.25f, 0.20f, 1f);

    private void Awake()
    {
        if (shooter == null)
            shooter = FindAnyObjectByType<PlayerChargeShooter>();

        if (fill != null)
            fill.fillAmount = 0f;
    }

    private void OnEnable()
    {
        if (shooter != null)
            shooter.OnChargeProgress += HandleCharge;
    }

    private void OnDisable()
    {
        if (shooter != null)
            shooter.OnChargeProgress -= HandleCharge;
    }

    private void HandleCharge(ChargeTier tier, float progress)
    {
        if (fill == null)
            return;

        fill.fillAmount = tier == ChargeTier.None ? 0f : Mathf.Max(0.02f, progress);
        fill.color = tier switch
        {
            ChargeTier.Low => lowColor,
            ChargeTier.Medium => mediumColor,
            ChargeTier.High => highColor,
            _ => Color.white
        };
    }
}
