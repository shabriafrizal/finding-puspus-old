using UnityEngine;

/// <summary>
/// Shared particle emitters for combat feedback. Nothing is spawned per hit: a few
/// always-playing systems are reused (sparks, death smoke, escaping souls, dash dust
/// and heal sparkles) and each particle gets its own colour, position and velocity, so
/// a burst allocates no GameObject and no array.
/// </summary>
public static class HitParticles
{
    private const int BurstCount = 8;
    private const float MinSpeed = 1.5f;
    private const float MaxSpeed = 3.5f;
    private const float ParticleLifetime = 0.25f;
    private const float ParticleSize = 0.12f;
    private const float GravityModifier = 0.4f;

    private const int SmokeCount = 14;
    private const float SmokeMinSpeed = 0.4f;
    private const float SmokeMaxSpeed = 1.4f;
    private const float SmokeLifetime = 0.9f;
    private const float SmokeSize = 0.45f;
    private const float SmokeGravity = -0.05f;
    private const string SmokeSpritePath = "Particles/particle_smoke";

    private const float SoulSpeed = 0.8f;
    private const float SoulLifetime = 1.5f;
    private const float SoulSize = 2.1f; // The boo-ghost art has wide transparent margins.
    private const float SoulGravity = -0.15f; // Negative gravity: the ghost accelerates upward.
    private const string SoulSpritePath = "Particles/particle_soul";

    private const int DustCount = 6;
    private const float DustMinSpeed = 0.6f;
    private const float DustMaxSpeed = 1.6f;
    private const float DustLifetime = 0.3f;
    private const float DustSize = 0.32f;
    private const float DustGravity = -0.02f;

    private const float HealMinSpeed = 0.6f;
    private const float HealMaxSpeed = 1.8f;
    private const float HealLifetime = 0.6f;
    private const float HealSize = 0.18f;
    private const float HealGravity = -0.4f; // Negative gravity: sparkles drift upward.
    private static readonly Color HealColor = new Color32(0x5F, 0xE0, 0x02, 0xFF); // bright heal green
    private static readonly Color HealPaleColor = new Color32(0xC4, 0xDB, 0xB4, 0xFF); // low-saturation sage
    private const float HealColorCycle = 1f; // Ping-pong cycles per second.
    private const string HealSpritePath = "Particles/particle_heal";

    private static ParticleSystem sparks;
    private static ParticleSystem smoke;
    private static ParticleSystem souls;
    private static ParticleSystem dust;
    private static ParticleSystem heal;
    private static Texture2D healTexture;
    private static Texture2D soulTexture;
    private static Texture2D smokeTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // The emitters are plain scene objects, so leftover references are fake-null
        // after the next scene load and simply get rebuilt.
        sparks = null;
        smoke = null;
        souls = null;
        dust = null;
        heal = null;
        healTexture = null;
        soulTexture = null;
        smokeTexture = null;
    }

    /// <summary>Bursts a handful of tinted sparks at <paramref name="position"/>.</summary>
    public static void Burst(Vector3 position, Color color)
    {
        if (sparks == null && !TryCreate("[HitParticles]", GravityModifier, 190, out sparks))
            return;

        for (int i = 0; i < BurstCount; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;

            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = direction * Random.Range(MinSpeed, MaxSpeed),
                startColor = color,
                startSize = ParticleSize * Random.Range(0.7f, 1.2f),
                startLifetime = ParticleLifetime
            }, 1);
        }
    }

    /// <summary>
    /// Puffs a white smoke cloud at <paramref name="position"/>. Used when a
    /// killable target dies; it rises and fades instead of falling like sparks.
    /// </summary>
    public static void SmokeBurst(Vector3 position)
    {
        if (smoke == null && !TryCreate("[DeathSmoke]", SmokeGravity, 189, out smoke, SmokeSprite))
            return;

        Color color = new Color(1f, 1f, 1f, 0.9f);

        for (int i = 0; i < SmokeCount; i++)
        {
            Vector2 direction = Random.insideUnitCircle;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;

            // Bias upward so the puff reads as smoke rather than dust.
            direction = (direction + Vector2.up * 0.6f).normalized;

            smoke.Emit(new ParticleSystem.EmitParams
            {
                position = position + (Vector3)(Random.insideUnitCircle * 0.15f),
                velocity = direction * Random.Range(SmokeMinSpeed, SmokeMaxSpeed),
                startColor = color,
                startSize = SmokeSize * Random.Range(0.7f, 1.3f),
                startLifetime = SmokeLifetime * Random.Range(0.7f, 1.1f)
            }, 1);
        }
    }

    /// <summary>
    /// Sends a single ghost drifting up out of a dead target. It keeps rising and
    /// fades out over its lifetime.
    /// </summary>
    public static void SoulEscape(Vector3 position)
    {
        if (souls == null && !TryCreate("[SoulEscape]", SoulGravity, 189, out souls, SoulSprite))
            return;

        souls.Emit(new ParticleSystem.EmitParams
        {
            position = position,
            velocity = new Vector2(Random.Range(-0.15f, 0.15f), SoulSpeed),
            startColor = Color.white,
            startSize = SoulSize,
            startLifetime = SoulLifetime
        }, 1);
    }

    /// <summary>
    /// Kicks low dust off the feet behind a dash. <paramref name="direction"/>
    /// is the dash direction; the puffs fly the opposite way and settle fast.
    /// </summary>
    public static void DashDust(Vector3 position, Vector2 direction)
    {
        if (dust == null && !TryCreate("[DashDust]", DustGravity, 20, out dust))
            return;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.up;

        Color color = new Color(0.72f, 0.69f, 0.62f, 0.8f);

        for (int i = 0; i < DustCount; i++)
        {
            Vector2 spread = Random.insideUnitCircle * 0.8f;
            Vector2 velocity = -direction * Random.Range(DustMinSpeed, DustMaxSpeed) + spread;

            dust.Emit(new ParticleSystem.EmitParams
            {
                position = position + (Vector3)(Random.insideUnitCircle * 0.1f),
                velocity = velocity,
                startColor = color,
                startSize = DustSize * Random.Range(0.7f, 1.2f),
                startLifetime = DustLifetime * Random.Range(0.7f, 1.2f)
            }, 1);
        }
    }

    /// <summary>
    /// Emits rising green sparkles at <paramref name="position"/>. One sparkle reads as
    /// an idle glint on a health pickup; a dozen make the absorb burst.
    /// </summary>
    public static void HealSparkles(Vector3 position, int count)
    {
        if (count <= 0)
            return;

        if (heal == null && !TryCreate("[HealSparkles]", HealGravity, 191, out heal, HealSprite, true))
            return;

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Random.insideUnitCircle;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;

            // Bias upward: a heal glint rises rather than sprays sideways.
            direction = (direction * 0.5f + Vector2.up * 0.5f).normalized;

            heal.Emit(new ParticleSystem.EmitParams
            {
                position = position + (Vector3)(Random.insideUnitCircle * 0.2f),
                velocity = direction * Random.Range(HealMinSpeed, HealMaxSpeed),
                startColor = HealTint(Time.time),
                startSize = HealSize * Random.Range(0.7f, 1.3f),
                startLifetime = HealLifetime * Random.Range(0.7f, 1.2f),
                rotation = Random.Range(0f, Mathf.PI * 2f)
            }, 1);
        }
    }

    /// <summary>
    /// Heal tint at <paramref name="time"/>: ping-pongs between `#5FE002` and `#C4DBB4`,
    /// one full cycle per second. Particles and `HealthPickup` share it so they pulse together.
    /// </summary>
    public static Color HealTint(float time)
    {
        return Color.Lerp(HealColor, HealPaleColor, Mathf.PingPong(time * HealColorCycle, 1f));
    }

    /// <summary>Heal art texture; loaded once and cleared by the play-mode reset hook.</summary>
    private static Texture2D HealSprite => LoadTexture(HealSpritePath, ref healTexture);

    /// <summary>Soul art texture; loaded once and cleared by the play-mode reset hook.</summary>
    private static Texture2D SoulSprite => LoadTexture(SoulSpritePath, ref soulTexture);

    /// <summary>Smoke art texture; loaded once and cleared by the play-mode reset hook.</summary>
    private static Texture2D SmokeSprite => LoadTexture(SmokeSpritePath, ref smokeTexture);

    private static Texture2D LoadTexture(string path, ref Texture2D cache)
    {
        if (cache == null)
        {
            Sprite sprite = Resources.Load<Sprite>(path);
            cache = sprite != null ? sprite.texture : null;
        }

        return cache;
    }

    private static bool TryCreate(string name, float gravityModifier, int sortingOrder,
        out ParticleSystem created, Texture2D texture = null, bool spin = false)
    {
        created = null;

        // The 2D sprite shader is guaranteed by the URP 2D renderer; the built-in
        // sprite shader is the editor fallback.
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader == null)
            return false;

        GameObject host = new GameObject(name);
        ParticleSystem particles = host.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        // duration is left at its default: it cannot be written while the system is
        // playing (AddComponent starts it), and it does not matter with zero emission.
        main.startSpeed = 0f;
        main.startLifetime = ParticleLifetime;
        main.startSize = ParticleSize;
        main.gravityModifier = gravityModifier;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // Nothing emits on its own: Burst pushes everything through Emit().
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(new Gradient
        {
            alphaKeys = new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = false;

        ParticleSystemRenderer renderer = host.GetComponent<ParticleSystemRenderer>();
        Material material = new Material(shader);

        if (texture != null)
        {
            material.mainTexture = texture;

            if (spin)
            {
                // The heal glints read as tumbling dots once the sprite spins as it drifts.
                ParticleSystem.RotationOverLifetimeModule spinOverLifetime = particles.rotationOverLifetime;
                spinOverLifetime.enabled = true;
                spinOverLifetime.z = new ParticleSystem.MinMaxCurve(-360f, 360f);
            }
        }

        renderer.material = material;
        renderer.sortingOrder = sortingOrder;

        particles.Play();
        created = particles;
        return true;
    }
}
