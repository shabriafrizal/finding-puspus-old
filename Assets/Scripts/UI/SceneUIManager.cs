using TMPro;
using UnityEngine;

/// <summary>
/// Scene-specific UI listener. Subscribes to GameManager state/score events
/// and toggles the HUD, pause, game over and victory panels.
/// </summary>
public class SceneUIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("HUD (optional)")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private string scoreFormat = "Score: {0}";

    private void OnEnable()
    {
        GameManager.OnStateChanged += HandleStateChanged;
        GameManager.OnScoreChanged += HandleScoreChanged;
    }

    private void OnDisable()
    {
        GameManager.OnStateChanged -= HandleStateChanged;
        GameManager.OnScoreChanged -= HandleScoreChanged;
    }

    private void Start()
    {
        if (GameManager.Instance == null)
            return;

        HandleStateChanged(GameManager.Instance.CurrentState);
        HandleScoreChanged(GameManager.Instance.Score);
    }

    private void HandleStateChanged(GameState state)
    {
        if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
        if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
        if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
        if (victoryPanel != null) victoryPanel.SetActive(state == GameState.Victory);
    }

    private void HandleScoreChanged(int score)
    {
        if (scoreText != null)
            scoreText.text = string.Format(scoreFormat, score);
    }
}
