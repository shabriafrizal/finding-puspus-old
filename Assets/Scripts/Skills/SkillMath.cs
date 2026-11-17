using System;

/// <summary>
/// Skill level math. Levels scale additively on the base value:
/// cooldown = base * (1 - reductionPerLevel * steps),
/// duration = base * (1 + bonusPerLevel * steps),
/// value    = base + perLevel * steps,
/// where steps = level - 1. Nothing compounds on the previous level.
/// No Unity dependency so the math can be tested outside the editor.
/// </summary>
public static class SkillMath
{
    public static int ClampLevel(int level, int maxLevel)
    {
        return Math.Max(1, Math.Min(level, Math.Max(1, maxLevel)));
    }

    public static int Steps(int level, int maxLevel)
    {
        return ClampLevel(level, maxLevel) - 1;
    }

    public static float Cooldown(float baseCooldown, float reductionPerLevel, int level, int maxLevel)
    {
        float factor = 1f - reductionPerLevel * Steps(level, maxLevel);
        return Math.Max(0.1f, baseCooldown * factor);
    }

    public static float Duration(float baseDuration, float bonusPerLevel, int level, int maxLevel)
    {
        float factor = 1f + bonusPerLevel * Steps(level, maxLevel);
        return Math.Max(0f, baseDuration * factor);
    }

    public static float Value(float baseValue, float perLevel, int level, int maxLevel)
    {
        return baseValue + perLevel * Steps(level, maxLevel);
    }

    public static int IntValue(float baseValue, float perLevel, int level, int maxLevel)
    {
        return (int)Math.Round(Value(baseValue, perLevel, level, maxLevel), MidpointRounding.AwayFromZero);
    }
}
