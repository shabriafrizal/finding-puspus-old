using UnityEngine;

/// <summary>
/// Health pickup dropped where a killable target died. It bobs in place, then
/// homes into the player once they come close and heals them on contact.
/// The ring art is a runtime-generated placeholder until a real sprite exists.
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

    private static Sprite placeholderSprite;

    private float healAmount;
    private PlayerStats player;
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
        renderer.sprite = PlaceholderSprite;
        renderer.color = new Color(0.35f, 1f, 0.55f, 0.95f);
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

    /// <summary>
    /// White ring built in memory so the pickup needs no art asset yet.
    /// A destroyed sprite compares equal to null, so this rebuilds after Play Mode.
    /// </summary>
    private static Sprite PlaceholderSprite
    {
        get
        {
            if (placeholderSprite != null)
                return placeholderSprite;

            const int size = 32;
            const float center = (size - 1) * 0.5f;
            const float outer = size * 0.5f;
            const float inner = outer * 0.55f;

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "HealthPickupRing"
            };

            Color32[] pixels = new Color32[size * size];
            Vector2 middle = new Vector2(center, center);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), middle);
                    float edge = Mathf.Min(outer - distance, distance - inner);
                    byte alpha = (byte)(Mathf.Clamp01(edge + 0.5f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            placeholderSprite = Sprite.Create(
                texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            placeholderSprite.name = "HealthPickupRing";

            return placeholderSprite;
        }
    }
}
