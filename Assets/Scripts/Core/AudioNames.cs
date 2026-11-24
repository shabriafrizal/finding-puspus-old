/// <summary>
/// Compile-time names for every entry in <see cref="AudioLibrarySO"/>.
/// Prefer these over raw strings, for example:
/// AudioManager.Instance.PlaySFX(AudioNames.Player_Attack);
/// </summary>
public static class AudioNames
{
    // Player
    public const string Player_Hit = "Player_Hit";
    public const string Player_Charge = "Player_Charge";
    public const string Player_Attack = "Player_Attack";
    public const string Player_Walk = "Player_Walk";

    // Melee enemy
    public const string Melee_Walk = "Melee_Walk";
    public const string Melee_Hit = "Melee_Hit";
    public const string Melee_Attack = "Melee_Attack";
    public const string Melee_Die = "Melee_Die";

    // Ranged enemy
    public const string Range_Walk = "Range_Walk";
    public const string Range_Hit = "Range_Hit";
    public const string Range_Attack = "Range_Attack";
    public const string Range_Die = "Range_Die";

    // Tank enemy
    public const string Tank_Walk = "Tank_Walk";
    public const string Tank_Hit = "Tank_Hit";
    public const string Tank_Attack = "Tank_Attack";
    public const string Tank_Die = "Tank_Die";

    // Boss
    public const string Boss_Walk = "Boss_Walk";
    public const string Boss_Hit = "Boss_Hit";
    public const string Boss_Attack = "Boss_Attack";
    public const string Boss_Die = "Boss_Die";

    // Music
    public const string Music_Lobby = "Music_Lobby";
    public const string Music_Arena_Training = "Music_Arena_Training";
    public const string Music_Arena_Stage1 = "Music_Arena_Stage1";
    public const string Music_Arena_Stage2 = "Music_Arena_Stage2";
    public const string Music_Arena_Stage3 = "Music_Arena_Stage3";
    public const string Music_Arena_Stage4 = "Music_Arena_Stage4";
    public const string Music_Arena_Stage5 = "Music_Arena_Stage5";
    public const string Music_Arena_Stage6 = "Music_Arena_Stage6";
    public const string Music_Arena_Stage7 = "Music_Arena_Stage7";
    public const string Music_Arena_Stage8 = "Music_Arena_Stage8";
    public const string Music_Arena_Stage9 = "Music_Arena_Stage9";
    public const string Music_Arena_Stage10 = "Music_Arena_Stage10";
    public const string Music_BossStage = "Music_BossStage";
}
