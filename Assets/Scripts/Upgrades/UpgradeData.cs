using UnityEngine;

public enum UpgradeCategory { Stat, Active }

/// <summary>
/// One stage-upgrade option. Stat cards add their percentage to the additive
/// stat pool; Active cards point at (or resolve) a SkillData asset.
/// </summary>
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Roguelike/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    public string upgradeName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    public UpgradeCategory category;

    [Header("If Category == Stat (e.g. 0.15 = +15%)")]
    public StatType statType;
    [Tooltip("Percent bonus for most stats. Crit Rate is flat chance points (0.05 = +5%).")]
    public float percentBonus = 0.10f;

    [Header("If Category == Active")]
    public string abilityID;
    public SkillData skill;
}
