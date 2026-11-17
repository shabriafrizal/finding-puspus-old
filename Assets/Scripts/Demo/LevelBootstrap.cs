using UnityEngine;

/// <summary>
/// Scene-specific bootstrap used by level scenes. It makes pressing Play
/// directly on a level work: GameManager starts in MainMenu, so the level
/// promotes itself to Playing. It does nothing when a menu already started
/// the session.
/// </summary>
public class LevelBootstrap : MonoBehaviour
{
    [SerializeField] private bool promoteToPlayingOnDirectPlay = true;

    private void Awake()
    {
        if (!promoteToPlayingOnDirectPlay || GameManager.Instance == null)
            return;

        if (GameManager.Instance.CurrentState == GameState.MainMenu)
            GameManager.Instance.SetState(GameState.Playing);
    }
}
