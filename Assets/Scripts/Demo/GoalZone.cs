using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fires when the player reaches this trigger: loads the next level, or ends
/// the run when no next scene is set. Kept disabled by StageController until
/// the stage reward has been picked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class GoalZone : MonoBehaviour
{
    [Tooltip("Next level scene. Leave empty to finish the run.")]
    [SerializeField] private string nextSceneName;

    [SerializeField] private bool onlyOnce = true;

    private bool fired;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (fired && onlyOnce)
            return;

        // The top-down player uses PlayerStats; the platformer demo uses PlayerHealth.
        PlayerStats player = other.GetComponentInParent<PlayerStats>();

        if (player == null && other.GetComponentInParent<PlayerHealth>() == null)
            return;

        fired = true;

        // Carry the current health into the next level.
        if (player != null)
            RunState.CaptureHealth(player.CurrentHealth, player.GetMaxHealth());

        if (!string.IsNullOrWhiteSpace(nextSceneName))
        {
            if (GameManager.Instance != null)
                GameManager.Instance.LoadLevel(nextSceneName);
            else if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadScene(nextSceneName);
            else
                SceneManager.LoadScene(nextSceneName);

            return;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.TriggerVictory();
    }

    private void OnDrawGizmos()
    {
        if (TryGetComponent(out BoxCollider2D box))
        {
            Gizmos.color = new Color(0.35f, 1f, 0.45f, 0.25f);
            Gizmos.DrawCube(box.bounds.center, box.bounds.size);
        }
    }
}
