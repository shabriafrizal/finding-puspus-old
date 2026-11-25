using TMPro;
using UnityEngine;

/// <summary>
/// Small debug readout for the roguelike test scene. It proves that stat
/// upgrades are applied immediately (damage/speed/bullet/size/crit/max HP).
/// </summary>
public class StatsDebugUI : MonoBehaviour
{
    private const string StatLabels = "DMG\nSPD\nBULLET\nSIZE\nCRIT\nMAX HP";

    [SerializeField] private PlayerStats stats;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private TMP_Text labelsText;

    private void Awake()
    {
        ResolveStats();
    }

    /// <summary>
    /// PlayerStats applies the run bonuses in its own Awake, which can run after
    /// this HUD's OnEnable on a freshly loaded level. Refresh once more after
    /// every Awake has run so the readout matches the carried upgrades.
    /// </summary>
    private void Start()
    {
        Refresh();
    }

    private void OnEnable()
    {
        ResolveStats();

        if (stats == null)
            return;

        stats.OnStatsUpdated += Refresh;
        Refresh();
    }

    private void ResolveStats()
    {
        if (stats == null)
            stats = FindAnyObjectByType<PlayerStats>();
    }

    private void OnDisable()
    {
        if (stats != null)
            stats.OnStatsUpdated -= Refresh;
    }

    private void Refresh()
    {
        if (statsText == null || stats == null)
            return;

        if (labelsText != null && labelsText.text != StatLabels)
            labelsText.text = StatLabels;

        statsText.text =
            $"{stats.GetAttackDamage():0.0}\n" +
            $"{stats.GetMoveSpeed():0.0}\n" +
            $"{stats.GetBulletSpeed():0.0}\n" +
            $"{stats.GetBulletSize():0.0}\n" +
            $"{stats.GetCritChance() * 100f:0}% / {stats.GetCritDamage() * 100f:0}%\n" +
            $"{stats.GetMaxHealth():0}";
    }
}
