using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns the game-flow state, score and global pause. Everything else talks to
/// it through static events, then cleans up its subscription in OnDisable.
/// </summary>
public class GameManager : Singleton<GameManager>
{
    public static event Action<GameState> OnStateChanged;
    public static event Action<int> OnScoreChanged;

    [Header("Pause")]
    [SerializeField] private bool allowEscapeToggle = true;

    public GameState CurrentState { get; private set; } = GameState.MainMenu;
    public int Score { get; private set; }

    /// <summary>
    /// Set to false while a modal screen (for example the stage-upgrade
    /// selection) owns the pause/time-scale state. Escape is ignored then.
    /// </summary>
    public bool PauseInputEnabled { get; private set; } = true;

    // Static events survive Play Mode when Domain Reload is disabled. Clear
    // them before the next run so destroyed subscribers do not linger.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnStateChanged = null;
        OnScoreChanged = null;
        ResetInstance();
    }

    private void Update()
    {
        if (!allowEscapeToggle || !PauseInputEnabled)
            return;

        // This project uses the new Input System (Project Settings > Player >
        // Active Input Handling = Input System Package). Escape is intentionally
        // read directly so the kit works before any Input Actions are set up.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            TogglePause();
    }

    public void TogglePause()
    {
        switch (CurrentState)
        {
            case GameState.Playing:
                SetState(GameState.Paused);
                break;
            case GameState.Paused:
                SetState(GameState.Playing);
                break;
        }
    }

    public void Pause()
    {
        if (CurrentState == GameState.Playing)
            SetState(GameState.Paused);
    }

    public void SetPauseInputEnabled(bool enabled)
    {
        PauseInputEnabled = enabled;
    }

    public void Resume()
    {
        if (CurrentState == GameState.Paused)
            SetState(GameState.Playing);
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;
        Time.timeScale = newState == GameState.Paused ? 0f : 1f;
        OnStateChanged?.Invoke(CurrentState);
    }

    /// <summary>Resets score and loads the first level.</summary>
    public void StartNewGame(string firstLevelSceneName)
    {
        RunState.Reset();
        ResetScore();
        SetState(GameState.Playing);
        LoadScene(firstLevelSceneName);
    }

    public void GoToMainMenu(string mainMenuSceneName)
    {
        SetState(GameState.MainMenu);
        LoadScene(mainMenuSceneName);
    }

    /// <summary>Loads the next level of the run and keeps the game in Playing.</summary>
    public void LoadLevel(string sceneName)
    {
        SetState(GameState.Playing);
        LoadScene(sceneName);
    }

    public void RestartCurrentLevel()
    {
        SetState(GameState.Playing);

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.ReloadCurrentScene();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void AddScore(int amount)
    {
        Score += amount;
        OnScoreChanged?.Invoke(Score);
    }

    public void ResetScore()
    {
        Score = 0;
        OnScoreChanged?.Invoke(Score);
    }

    public void TriggerGameOver()
    {
        if (CurrentState == GameState.GameOver)
            return;

        SetState(GameState.GameOver);
    }

    public void TriggerVictory()
    {
        if (CurrentState == GameState.Victory)
            return;

        SetState(GameState.Victory);
    }

    private static void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("GameManager: cannot load an empty scene name.");
            return;
        }

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }
}
