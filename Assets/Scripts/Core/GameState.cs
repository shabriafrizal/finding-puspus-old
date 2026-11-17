/// <summary>
/// High-level flow of a jam-sized game. Kept as a tiny enum so every system
/// (UI, player, audio) can react to the same vocabulary.
/// </summary>
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    GameOver,
    Victory
}
