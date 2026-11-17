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
        if (stats == null)
            stats = FindAnyObjectByType<PlayerStats>();
    }

    private void OnEnable()
    {
        if (stats == null)
            return;

        stats.OnStatsUpdated += Refresh;
        Refresh();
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
