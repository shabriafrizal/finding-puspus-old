using UnityEngine;

/// <summary>Fires Victory when the player reaches this trigger.</summary>
[RequireComponent(typeof(Collider2D))]
public class GoalZone : MonoBehaviour
{
    [SerializeField] private bool onlyOnce = true;

    private bool fired;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (fired && onlyOnce)
            return;

        if (other.GetComponentInParent<PlayerHealth>() == null)
            return;

        fired = true;

        if (GameManager.Instance != null)
            GameManager.Instance.TriggerVictory();
    }
}
