using UnityEngine;

/// <summary>
/// Builds enemy bullets at runtime, so runtime-spawned enemies (the boss and its
/// minions) need no projectile prefab. The bullet is a trigger
/// <see cref="EnemyProjectile"/> with the standard owner/allied-enemy filtering.
/// </summary>
public static class EnemyShots
{
    private const string ShotSpriteResourcePath = "Boss/BossProjectile";

    private static Sprite solidSprite;
    private static Sprite shotSprite;

    /// <summary>1-unit white square shared by runtime enemies and their bullets.</summary>
    public static Sprite SolidSprite
    {
        get
        {
            if (solidSprite != null)
                return solidSprite;

            Texture2D texture = Texture2D.whiteTexture;
            solidSprite = Sprite.Create(
                texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 4f);
            solidSprite.name = "EnemyShotSquare";
            solidSprite.hideFlags = HideFlags.HideAndDontSave;
            return solidSprite;
        }
    }

    /// <summary>Boss bullet art; falls back to the pink square when the asset is missing.</summary>
    public static Sprite ShotSprite
    {
        get
        {
            if (shotSprite == null)
                shotSprite = Resources.Load<Sprite>(ShotSpriteResourcePath);

            return shotSprite != null ? shotSprite : SolidSprite;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticCaches()
    {
        solidSprite = null;
        shotSprite = null;
    }

    /// <summary>Spawns one bullet headed along <paramref name="direction"/>.</summary>
    public static EnemyProjectile Spawn(float damage, Vector2 origin, Vector2 direction,
        float speed, float size, float lifetime, GameObject owner)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return null;

        direction.Normalize();

        GameObject shot = new GameObject("EnemyShot");
        shot.transform.position = origin;
        shot.transform.right = direction;
        shot.transform.localScale = Vector3.one * Mathf.Max(0.05f, size);

        SpriteRenderer renderer = shot.AddComponent<SpriteRenderer>();
        Sprite sprite = ShotSprite;
        renderer.sprite = sprite;
        renderer.color = sprite == SolidSprite
            ? new Color(1f, 0.45f, 0.9f, 1f)
            : Color.white;
        // Above the character Y-sort band; enemy bullets must stay readable.
        renderer.sortingOrder = 180;

        Rigidbody2D body = shot.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.linearDamping = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        CircleCollider2D collider = shot.AddComponent<CircleCollider2D>();
        collider.radius = 0.5f;
        collider.isTrigger = true;

        // Last, so its Awake caches the body and collider added above.
        EnemyProjectile projectile = shot.AddComponent<EnemyProjectile>();
        projectile.Initialize(damage, direction, speed, lifetime, owner, 0);
        return projectile;
    }
}
