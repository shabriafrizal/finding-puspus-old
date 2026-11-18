using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Turns PlayerChargeShooter.OnChargeProgress into a simple white bar.
/// Hidden while idle, fades in while charging and fades back out on release.
/// </summary>
public class ChargeBarUI : MonoBehaviour
{
    [SerializeField] private PlayerChargeShooter shooter;
    [SerializeField] private Image fill;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 0.35f;

    private CanvasGroup group;
    private bool charging;

    private void Awake()
    {
        if (shooter == null)
            shooter = FindAnyObjectByType<PlayerChargeShooter>();

        if (fill != null)
            fill.fillAmount = 0f;

        // Fade the bar's own root, not whichever object hosts this component: if the
        // component sits on a HUD root, fading it would hide every panel.
        Transform barRoot = fill != null && fill.transform.parent != null
            ? fill.transform.parent
            : transform;

        group = barRoot.GetComponent<CanvasGroup>();
        if (group == null)
            group = barRoot.gameObject.AddComponent<CanvasGroup>();

        group.alpha = 0f;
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

    private void Update()
    {
        float target = charging ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(
            group.alpha, target, Time.deltaTime / Mathf.Max(0.01f, fadeDuration));
    }

    private void HandleCharge(ChargeTier tier, float progress)
    {
        charging = tier != ChargeTier.None;

        if (fill == null)
            return;

        fill.fillAmount = tier == ChargeTier.None ? 0f : Mathf.Max(0.02f, progress);
    }
}
