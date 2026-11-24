using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single source of truth for the three skills and their base values.
/// Prefers SkillData assets in Resources/Skills (created by the installer) and
/// falls back to in-memory defaults, so the game also runs on a scene that was
/// never set up through the editor menu.
/// </summary>
public static class SkillLibrary
{
    private static readonly Dictionary<SkillType, SkillData> cache = new Dictionary<SkillType, SkillData>();
    private static bool resourcesScanned;

    /// <summary>Bump when the skill set changes; the installer stamps this into StageUpgradeUI.</summary>
    public const int ContentVersion = 2;

    public static void ResetCache()
    {
        cache.Clear();
        resourcesScanned = false;
    }

    /// <summary>Play Mode can run without a domain reload; drop destroyed runtime assets.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ResetCache();
    }

    public static SkillData Get(SkillType type)
    {
        if (cache.TryGetValue(type, out SkillData cached) && cached != null)
            return cached;

        if (!resourcesScanned)
        {
            resourcesScanned = true;
            foreach (SkillData asset in Resources.LoadAll<SkillData>("Skills"))
            {
                if (asset != null)
                    cache[asset.type] = asset;
            }
        }

        if (cache.TryGetValue(type, out cached) && cached != null)
            return cached;

        SkillData created = CreateDefault(type);
        cache[type] = created;
        return created;
    }

    /// <summary>Resolves an upgrade's skill, including legacy assets that only store an abilityID.</summary>
    public static SkillData Resolve(UpgradeData upgrade)
    {
        if (upgrade == null)
            return null;

        if (upgrade.skill != null)
        {
            cache[upgrade.skill.type] = upgrade.skill;
            return upgrade.skill;
        }

        if (TryParseType(upgrade.abilityID, out SkillType type))
            return Get(type);

        return null;
    }

    public static bool TryParseType(string id, out SkillType type)
    {
        type = default;
        if (string.IsNullOrWhiteSpace(id))
            return false;

        if (Enum.TryParse(id, true, out type) && Enum.IsDefined(typeof(SkillType), type))
            return true;

        string compact = id.Replace(" ", "").Replace("_", "").Replace("-", "");
        return Enum.TryParse(compact, true, out type) && Enum.IsDefined(typeof(SkillType), type);
    }

    /// <summary>Builds a SkillData from the pure definition; exact spec values live in SkillDefinition.</summary>
    public static SkillData CreateDefault(SkillType type)
    {
        SkillDefinition definition = SkillDefinition.Get(type);

        SkillData skill = ScriptableObject.CreateInstance<SkillData>();
        skill.type = definition.Type;
        skill.skillName = definition.Name;
        skill.description = definition.Description;
        skill.maxLevel = definition.MaxLevel;
        skill.baseCooldown = definition.Cooldown;
        skill.cooldownReductionPerLevel = definition.CooldownReductionPerLevel;
        skill.baseDuration = definition.Duration;
        skill.durationBonusPerLevel = definition.DurationBonusPerLevel;
        skill.baseValue = definition.BaseValue;
        skill.valuePerLevel = definition.ValuePerLevel;
        skill.icon = Resources.Load<Sprite>($"UI/Skills/Skill_{IconName(type)}");
        return skill;
    }

    private static string IconName(SkillType type)
    {
        switch (type)
        {
            case SkillType.BubbleShield: return "Shield";
            case SkillType.MultiShot: return "Multishot";
            default: return "Dash";
        }
    }
}
