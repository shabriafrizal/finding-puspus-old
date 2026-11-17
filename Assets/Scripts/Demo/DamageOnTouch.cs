using UnityEngine;

/// <summary>Repeatedly damages any PlayerHealth that touches this collider.</summary>
[RequireComponent(typeof(Collider2D))]
public class DamageOnTouch : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private float tickInterval = 0.8f;

    private float nextTickTime;

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamage(collision.collider);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider2D other)
    {
        if (Time.time < nextTickTime)
            return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damage);
            nextTickTime = Time.time + tickInterval;
            return;
        }

        // The roguelike top-down player uses PlayerStats instead of PlayerHealth.
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats == null)
            return;

        stats.TakeDamage(damage);
        nextTickTime = Time.time + tickInterval;
    }
}
