using TMPro;
using UnityEngine;

/// <summary>
/// Small debug readout for the roguelike test scene. It proves that stat
/// upgrades are applied immediately (damage/speed/charge/max HP).
/// </summary>
public class StatsDebugUI : MonoBehaviour
{
    [SerializeField] private PlayerStats stats;
    [SerializeField] private TMP_Text statsText;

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

        statsText.text =
            $"DMG {stats.GetAttackDamage():0.0}   " +
            $"SPD {stats.GetMoveSpeed():0.0}   " +
            $"BULLET {stats.GetBulletSpeed():0.0}   " +
            $"CRIT {stats.GetCritChance() * 100f:0}% / {stats.GetCritDamage() * 100f:0}%   " +
            $"MAX HP {stats.GetMaxHealth():0}";
    }
}
