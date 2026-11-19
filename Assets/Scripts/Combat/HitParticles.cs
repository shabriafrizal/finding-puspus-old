using UnityEngine;

/// <summary>
/// Shared particle emitters for combat feedback. Nothing is spawned per hit: a few
/// always-playing systems are reused (sparks, death smoke, dash dust and heal sparkles)
/// and each particle gets its own colour, position and velocity, so a burst allocates
/// no GameObject and no array.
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

    private const int DustCount = 6;
    private const float DustMinSpeed = 0.6f;
    private const float DustMaxSpeed = 1.6f;
    private const float DustLifetime = 0.3f;
    private const float DustSize = 0.32f;
    private const float DustGravity = -0.02f;

    private const float HealMinSpeed = 0.6f;
    private const float HealMaxSpeed = 1.8f;
    private const float HealLifetime = 0.6f;
    private const float HealSize = 0.1f;
    private const float HealGravity = -0.4f; // Negative gravity: sparkles drift upward.
    private static readonly Color HealColor = new Color(0.4f, 1f, 0.55f, 0.9f);

    private static ParticleSystem sparks;
    private static ParticleSystem smoke;
    private static ParticleSystem dust;
    private static ParticleSystem heal;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // The emitters are plain scene objects, so leftover references are fake-null
        // after the next scene load and simply get rebuilt.
        sparks = null;
        smoke = null;
        dust = null;
        heal = null;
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
    /// Puffs a low grey smoke cloud at <paramref name="position"/>. Used when a
    /// killable target dies; it rises and fades instead of falling like sparks.
    /// </summary>
    public static void SmokeBurst(Vector3 position)
    {
        if (smoke == null && !TryCreate("[DeathSmoke]", SmokeGravity, 189, out smoke))
            return;

        Color color = new Color(0.58f, 0.58f, 0.62f, 0.85f);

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

        if (heal == null && !TryCreate("[HealSparkles]", HealGravity, 191, out heal))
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
                startColor = HealColor,
                startSize = HealSize * Random.Range(0.7f, 1.3f),
                startLifetime = HealLifetime * Random.Range(0.7f, 1.2f)
            }, 1);
        }
    }

    private static bool TryCreate(string name, float gravityModifier, int sortingOrder, out ParticleSystem created)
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
        renderer.material = new Material(shader);
        renderer.sortingOrder = sortingOrder;

        particles.Play();
        created = particles;
        return true;
    }
}
