using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Reusable button handlers for menus. Drop this on a Canvas (which stays
/// active while panels toggle) and wire button OnClick events in the
/// Inspector — no per-menu scripts required.
/// </summary>
public class GameFlowUI : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string firstLevelSceneName = "Level_00";
    [SerializeField] private string restartSceneName = "Level_00";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public void StartNewGame()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StartNewGame(firstLevelSceneName);
        else
            SceneManager.LoadScene(firstLevelSceneName);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
            GameManager.Instance.RestartCurrentLevel();
        else if (SceneLoader.Instance != null)
            SceneLoader.Instance.ReloadCurrentScene();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>Starts a fresh run from the first scene, clearing run progress.</summary>
    public void RestartRun()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
            GameManager.Instance.StartNewGame(restartSceneName);
        else
            SceneManager.LoadScene(restartSceneName);
    }

    public void ResumeGame()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.Resume();
        else
            Time.timeScale = 1f;
    }

    public void PauseGame()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.Pause();
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
            GameManager.Instance.GoToMainMenu(mainMenuSceneName);
        else if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(mainMenuSceneName);
        else
            SceneManager.LoadScene(mainMenuSceneName);
    }

    public void LoadScene(string sceneName)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Playing);

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        PlayerPrefs.Save();

#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
