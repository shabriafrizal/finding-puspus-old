using UnityEngine;

/// <summary>
/// Tiny helpers used by the generated Level_01 debug buttons. Delete this
/// folder once the real game flow is hooked up.
/// </summary>
public class DemoDebugButtons : MonoBehaviour
{
    public void DamagePlayer(int amount)
    {
        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        if (player != null)
            player.TakeDamage(amount);
    }

    public void AddScore(int amount)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(amount);
    }

    public void TriggerVictory()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.TriggerVictory();
    }

    public void TriggerGameOver()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.TriggerGameOver();
    }
}
