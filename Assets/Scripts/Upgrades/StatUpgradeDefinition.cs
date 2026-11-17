/// <summary>
/// Pure definition of the seven supported stat upgrades. Safe to unit test
/// outside Unity and shared by the runtime fallback pool and the installer.
/// </summary>
public readonly struct StatUpgradeDefinition
{
    public readonly StatType Stat;
    public readonly string Name;
    public readonly string Description;
    public readonly float Bonus;

    private StatUpgradeDefinition(StatType stat, string name, string description, float bonus)
    {
        Stat = stat;
        Name = name;
        Description = description;
        Bonus = bonus;
    }

    public static readonly StatUpgradeDefinition[] All =
    {
        new StatUpgradeDefinition(StatType.MaxHealth, "+15% Max Health",
            "Increase maximum health by 15% and heal the gained amount.", 0.15f),
        new StatUpgradeDefinition(StatType.AttackDamage, "+10% Attack Damage",
            "All shots deal 10% more damage.", 0.10f),
        new StatUpgradeDefinition(StatType.MoveSpeed, "+10% Move Speed",
            "Move 10% faster.", 0.10f),
        new StatUpgradeDefinition(StatType.BulletSpeed, "+10% Bullet Speed",
            "Bullets travel 10% faster.", 0.10f),
        new StatUpgradeDefinition(StatType.BulletSize, "+15% Bullet Size",
            "Bullets are 15% bigger.", 0.15f),
        new StatUpgradeDefinition(StatType.CritRate, "+5% Crit Rate",
            "Critical hit chance +5% (flat). Base crit chance is 10%.", 0.05f),
        new StatUpgradeDefinition(StatType.CritDamage, "+20% Crit Damage",
            "Critical hits deal 20% more damage. Base crit damage is 150%.", 0.20f)
    };
}
