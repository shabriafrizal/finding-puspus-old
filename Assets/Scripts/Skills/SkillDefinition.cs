/// <summary>
/// Pure definition of the three supported skills. SkillData assets and the
/// runtime fallbacks are both built from these values, and tests can assert
/// them without a Unity runtime.
/// </summary>
public enum SkillType { Dash, BubbleShield, MultiShot }

public readonly struct SkillDefinition
{
    public readonly SkillType Type;
    public readonly string Name;
    public readonly string Description;
    public readonly int MaxLevel;
    public readonly float Cooldown;
    public readonly float CooldownReductionPerLevel;
    public readonly float Duration;
    public readonly float DurationBonusPerLevel;
    public readonly float BaseValue;
    public readonly float ValuePerLevel;

    private SkillDefinition(
        SkillType type, string name, string description, int maxLevel,
        float cooldown, float cooldownReductionPerLevel, float duration, float durationBonusPerLevel,
        float baseValue, float valuePerLevel)
    {
        Type = type;
        Name = name;
        Description = description;
        MaxLevel = maxLevel;
        Cooldown = cooldown;
        CooldownReductionPerLevel = cooldownReductionPerLevel;
        Duration = duration;
        DurationBonusPerLevel = durationBonusPerLevel;
        BaseValue = baseValue;
        ValuePerLevel = valuePerLevel;
    }

    public static SkillDefinition Get(SkillType type)
    {
        switch (type)
        {
            case SkillType.Dash:
                return new SkillDefinition(
                    SkillType.Dash, "Dash",
                    "Dash a short distance in your move direction (toward the cursor while standing still).",
                    3, 10f, 0f, 0.15f, 0f, 4f, 1.5f);

            case SkillType.BubbleShield:
                return new SkillDefinition(
                    SkillType.BubbleShield, "Bubble Shield",
                    "A bubble covers the next hit that would damage you.",
                    3, 20f, 0f, 10f, 0.5f, 1f, 0f);

            default:
                return new SkillDefinition(
                    SkillType.MultiShot, "Multi Shot",
                    "Shots fire 2 bullets in a spread.",
                    3, 15f, 0f, 5f, 0f, 2f, 1f);
        }
    }
}
