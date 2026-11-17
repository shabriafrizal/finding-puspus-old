using UnityEngine;

/// <summary>
/// Spawns the [SYSTEMS] prefab from Resources before the first scene loads.
/// This means you can press Play on any level and the managers still exist.
/// </summary>
public static class JamBootstrapper
{
    public const string SystemsResourceName = "[SYSTEMS]";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Execute()
    {
        // Domain Reload can be disabled in Enter Play Mode Options. In that
        // case the previous run's managers are already gone, but this guard
        // keeps us safe if a scene placed its own copy.
        if (GameManager.Instance != null)
            return;

        GameObject prefab = Resources.Load<GameObject>(SystemsResourceName);
        if (prefab == null)
        {
            Debug.LogWarning(
                "JamBootstrapper: no Resources/[SYSTEMS] prefab found. " +
                "Run Tools > Jam Starter Kit > Setup Project, or create the prefab manually.");
            return;
        }

        GameObject instance = Object.Instantiate(prefab);
        instance.name = SystemsResourceName;
        Object.DontDestroyOnLoad(instance);

        Debug.Log("JamBootstrapper: [SYSTEMS] initialized.");
    }
}
