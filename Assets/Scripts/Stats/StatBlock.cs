using System.Collections.Generic;

/// <summary>
/// Additive stat stacking. Every upgrade adds its percentage to one shared
/// bonus pool, so a stat is always <c>baseValue * (1 + totalBonus)</c>.
/// Two +10% picks give x1.20, never x1.21. No Unity dependency so the math
/// can be tested outside the editor.
/// </summary>
public class StatBlock
{
    private readonly Dictionary<StatType, float> bonuses = new Dictionary<StatType, float>();

    public float GetBonus(StatType stat)
    {
        return bonuses.TryGetValue(stat, out float value) ? value : 0f;
    }

    public float GetMultiplier(StatType stat)
    {
        return 1f + GetBonus(stat);
    }

    public void AddBonus(StatType stat, float percentBonus)
    {
        bonuses[stat] = GetBonus(stat) + percentBonus;
    }

    public void Clear()
    {
        bonuses.Clear();
    }

    /// <summary>Replaces this block's bonuses with another block's (same values, not a reference).</summary>
    public void CopyFrom(StatBlock other)
    {
        bonuses.Clear();

        if (other == null)
            return;

        foreach (var pair in other.bonuses)
            bonuses[pair.Key] = pair.Value;
    }
}
