using UnityEngine;

/// <summary>
/// Health pickup dropped where a killable target died. It bobs in place, then
/// homes into the player once they come close and heals them on contact.
/// </summary>
public class HealthPickup : MonoBehaviour
{
    private const float MagnetRadius = 4f;
    private const float MagnetSpeed = 10f;
    private const float CollectRadius = 0.55f;
    private const float Lifetime = 20f;
    private const float BobHeight = 0.12f;
    private const float BobSpeed = 3f;
    private const float SparkleInterval = 0.18f;
    private const int CollectSparkles = 12;
    private const string SpritePath = "Particles/particle_heal";

    private float healAmount;
    private PlayerStats player;
    private SpriteRenderer spriteRenderer;
    private Vector3 anchor;
    private float age;
    private float sparkleTimer;

    /// <summary>Spawns a pickup at <paramref name="position"/> for the given player.</summary>
    public static void Spawn(Vector3 position, float healAmount, PlayerStats player)
    {
        if (healAmount <= 0f || player == null)
            return;

        GameObject host = new GameObject("HealthPickup");
        host.transform.position = position;
        host.AddComponent<HealthPickup>().Initialize(healAmount, player);
    }

    private void Initialize(float amount, PlayerStats target)
    {
        healAmount = amount;
        player = target;
        anchor = transform.position;

        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = Resources.Load<Sprite>(SpritePath);
        // Starts at the bright end; Update ping-pongs it with the heal particles.
        renderer.color = HitParticles.HealTint(Time.time);
        spriteRenderer = renderer;
        // Sits just under characters but still depth-sorts with them.
        SpriteYSorter.Attach(renderer, transform, SpriteYSorter.CharacterBaseOrder - 2);

        transform.localScale = Vector3.one * 0.6f;
        HitParticles.HealSparkles(transform.position, 4);
    }

    private void Update()
    {
        if (player == null || player.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        age += Time.deltaTime;

        // Same ping-pong the heal particles sample, so the drop breathes with its sparkles.
        Color tint = HitParticles.HealTint(Time.time);
        tint.a = 0.95f;
        spriteRenderer.color = tint;

        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 playerPosition = player.transform.position;
        float distance = Vector3.Distance(transform.position, playerPosition);

        if (distance <= CollectRadius)
        {
            player.Heal(healAmount);
            HitParticles.HealSparkles(playerPosition, CollectSparkles);
            Destroy(gameObject);
            return;
        }

        if (distance <= MagnetRadius)
        {
            // Absorb toward the player; the ring nearly catches up before collection.
            transform.position = Vector3.MoveTowards(
                transform.position, playerPosition, MagnetSpeed * Time.deltaTime);
        }
        else
        {
            transform.position = anchor + Vector3.up * (Mathf.Sin(age * BobSpeed) * BobHeight);
        }

        sparkleTimer -= Time.deltaTime;

        if (sparkleTimer <= 0f)
        {
            sparkleTimer = SparkleInterval;
            HitParticles.HealSparkles(transform.position, 1);
        }
    }
}
