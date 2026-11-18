using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Turns PlayerChargeShooter.ReloadProgress into the reload bar.
/// Hidden while ready, fades in while the magazine refills.
/// </summary>
public class ReloadBarUI : MonoBehaviour
{
    [SerializeField] private PlayerChargeShooter shooter;
    [SerializeField] private Image fill;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 0.35f;

    private CanvasGroup group;

    private void Awake()
    {
        if (shooter == null)
            shooter = FindAnyObjectByType<PlayerChargeShooter>();

        if (fill != null)
            fill.fillAmount = 0f;

        group = GetComponent<CanvasGroup>();
        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();

        group.alpha = 0f;
    }

    private void Update()
    {
        bool reloading = shooter != null && shooter.IsReloading;

        if (fill != null)
            fill.fillAmount = reloading ? Mathf.Max(0.02f, shooter.ReloadProgress) : 0f;

        float target = reloading ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(
            group.alpha, target, Time.deltaTime / Mathf.Max(0.01f, fadeDuration));
    }
}
