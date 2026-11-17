using UnityEngine;

/// <summary>
/// Definition of an active skill. Levels scale additively on the base values:
/// cooldown = base * (1 - reductionPerLevel * steps), duration = base * (1 + bonusPerLevel * steps),
/// value = base + perLevel * steps. Steps = level - 1, so levels never compound.
/// Value meaning: Dash = distance, Bubble Shield = hits covered, Multi Shot = bullets per shot.
/// </summary>
[CreateAssetMenu(fileName = "NewSkill", menuName = "Roguelike/Skill Data")]
public class SkillData : ScriptableObject
{
    public string skillName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    public SkillType type;

    [Min(1)] public int maxLevel = 3;

    [Header("Cooldown (seconds)")]
    public float baseCooldown = 10f;
    [Range(0f, 0.75f)] public float cooldownReductionPerLevel = 0f;

    [Header("Duration (seconds)")]
    public float baseDuration = 0f;
    [Range(0f, 1f)] public float durationBonusPerLevel = 0f;

    [Header("Effect Value")]
    public float baseValue = 0f;
    public float valuePerLevel = 0f;

    public int ClampLevel(int level) => SkillMath.ClampLevel(level, maxLevel);
    public float GetCooldown(int level) => SkillMath.Cooldown(baseCooldown, cooldownReductionPerLevel, level, maxLevel);
    public float GetDuration(int level) => SkillMath.Duration(baseDuration, durationBonusPerLevel, level, maxLevel);
    public float GetValue(int level) => SkillMath.Value(baseValue, valuePerLevel, level, maxLevel);
    public int GetIntValue(int level) => SkillMath.IntValue(baseValue, valuePerLevel, level, maxLevel);
}
