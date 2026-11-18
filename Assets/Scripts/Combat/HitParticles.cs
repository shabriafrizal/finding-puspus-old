using UnityEngine;

/// <summary>
/// One shared particle emitter for hit feedback. Nothing is spawned per hit: the same
/// always-playing system is reused and each particle gets its own colour, position and
/// velocity, so a burst allocates no GameObject and no array.
/// </summary>
public static class HitParticles
{
    private const int BurstCount = 8;
    private const float MinSpeed = 1.5f;
    private const float MaxSpeed = 3.5f;
    private const float ParticleLifetime = 0.25f;
    private const float ParticleSize = 0.12f;
    private const float GravityModifier = 0.4f;

    private static ParticleSystem system;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // The emitter is a plain scene object, so a leftover reference is fake-null
        // after the next scene load and simply gets rebuilt.
        system = null;
    }

    /// <summary>Bursts a handful of tinted sparks at <paramref name="position"/>.</summary>
    public static void Burst(Vector3 position, Color color)
    {
        if (system == null && !TryCreate(out system))
            return;

        for (int i = 0; i < BurstCount; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;

            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = direction * Random.Range(MinSpeed, MaxSpeed),
                startColor = color,
                startSize = ParticleSize * Random.Range(0.7f, 1.2f),
                startLifetime = ParticleLifetime
            }, 1);
        }
    }

    private static bool TryCreate(out ParticleSystem created)
    {
        created = null;

        // The 2D sprite shader is guaranteed by the URP 2D renderer; the built-in
        // sprite shader is the editor fallback.
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader == null)
            return false;

        GameObject host = new GameObject("[HitParticles]");
        ParticleSystem particles = host.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        // duration is left at its default: it cannot be written while the system is
        // playing (AddComponent starts it), and it does not matter with zero emission.
        main.startSpeed = 0f;
        main.startLifetime = ParticleLifetime;
        main.startSize = ParticleSize;
        main.gravityModifier = GravityModifier;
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
        renderer.sortingOrder = 190;

        particles.Play();
        created = particles;
        return true;
    }
}
