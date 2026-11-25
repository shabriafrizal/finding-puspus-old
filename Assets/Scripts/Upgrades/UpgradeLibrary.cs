using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the only supported upgrade set: seven stat cards and one card per
/// skill. The editable assets under Resources/Upgrades are the source, so a
/// card's icon/name/description is whatever the ScriptableObject says; when
/// no asset exists yet the defaults are created in memory instead.
/// </summary>
public static class UpgradeLibrary
{
    /// <summary>Bump whenever the supported stat/skill set changes.</summary>
    public const int ContentVersion = 2;

    /// <summary>Resource folder holding the editable card assets.</summary>
    private const string UpgradesResourcePath = "Upgrades";

    /// <summary>Fallback art if a per-card icon is missing.</summary>
    private const string FallbackIconPath = "UI/StatDamage";

    private static List<UpgradeData> defaults;

    private static Dictionary<SkillType, Sprite> skillIcons;

    public static void ResetCache()
    {
        defaults = null;
        skillIcons = null;
    }

    /// <summary>Play Mode can run without a domain reload; drop destroyed runtime assets.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ResetCache();
    }

    public static List<UpgradeData> GetDefaults()
    {
        if (defaults == null || HasDestroyedEntry(defaults))
        {
            defaults = LoadAssetDefaults();
            if (defaults.Count == 0)
                defaults = BuildDefaults();
        }

        return new List<UpgradeData>(defaults);
    }

    private static List<UpgradeData> LoadAssetDefaults()
    {
        var pool = new List<UpgradeData>();
        foreach (UpgradeData upgrade in Resources.LoadAll<UpgradeData>(UpgradesResourcePath))
        {
            if (IsSupported(upgrade))
                pool.Add(upgrade);
        }

        return pool;
    }

    /// <summary>HUD art for a skill: its Active upgrade card's icon, or SkillData.icon when there is no card.</summary>
    public static Sprite GetSkillIcon(SkillData skill)
    {
        if (skill == null)
            return null;

        if (skillIcons == null)
        {
            skillIcons = new Dictionary<SkillType, Sprite>();
            foreach (UpgradeData upgrade in GetDefaults())
            {
                if (upgrade.category != UpgradeCategory.Active || upgrade.icon == null)
                    continue;

                SkillData resolved = SkillLibrary.Resolve(upgrade);
                if (resolved != null)
                    skillIcons[resolved.type] = upgrade.icon;
            }
        }

        return skillIcons.TryGetValue(skill.type, out Sprite icon) ? icon : skill.icon;
    }

    private static bool HasDestroyedEntry(List<UpgradeData> pool)
    {
        foreach (UpgradeData upgrade in pool)
        {
            if (upgrade == null)
                return true;
        }

        return false;
    }

    public static List<UpgradeData> GetPool(List<UpgradeData> serialized, int contentVersion)
    {
        if (contentVersion == ContentVersion && serialized != null)
        {
            var valid = new List<UpgradeData>();
            foreach (UpgradeData upgrade in serialized)
            {
                if (IsSupported(upgrade))
                    valid.Add(upgrade);
            }

            if (valid.Count > 0)
                return valid;
        }

        return GetDefaults();
    }

    public static UpgradeData CreateStatUpgrade(string name, string description, StatType stat, float percentBonus)
    {
        UpgradeData upgrade = ScriptableObject.CreateInstance<UpgradeData>();
        upgrade.upgradeName = name;
        upgrade.description = description;
        upgrade.category = UpgradeCategory.Stat;
        upgrade.statType = stat;
        upgrade.percentBonus = percentBonus;
        upgrade.icon = LoadIcon($"Stat_{stat}");
        return upgrade;
    }

    public static UpgradeData CreateSkillUpgrade(SkillData skill)
    {
        UpgradeData upgrade = ScriptableObject.CreateInstance<UpgradeData>();
        upgrade.upgradeName = skill.skillName;
        upgrade.description = skill.description;
        upgrade.category = UpgradeCategory.Active;
        upgrade.abilityID = skill.type.ToString();
        upgrade.skill = skill;
        upgrade.icon = skill.icon != null ? skill.icon : Resources.Load<Sprite>(FallbackIconPath);
        return upgrade;
    }

    private static Sprite LoadIcon(string name)
    {
        Sprite sprite = Resources.Load<Sprite>($"UI/Skills/{name}");
        return sprite != null ? sprite : Resources.Load<Sprite>(FallbackIconPath);
    }

    private static bool IsSupported(UpgradeData upgrade)
    {
        if (upgrade == null)
            return false;

        switch (upgrade.category)
        {
            case UpgradeCategory.Stat:
                return Enum.IsDefined(typeof(StatType), upgrade.statType);
            case UpgradeCategory.Active:
                return SkillLibrary.Resolve(upgrade) != null;
            default:
                return false;
        }
    }

    private static List<UpgradeData> BuildDefaults()
    {
        var pool = new List<UpgradeData>();

        foreach (StatUpgradeDefinition definition in StatUpgradeDefinition.All)
        {
            pool.Add(CreateStatUpgrade(
                definition.Name, definition.Description, definition.Stat, definition.Bonus));
        }

        foreach (SkillType type in Enum.GetValues(typeof(SkillType)))
            pool.Add(CreateSkillUpgrade(SkillLibrary.Get(type)));

        return pool;
    }
}
