using UnityEngine;

/// <summary>
/// Minimal singleton base for the persistent managers inside [SYSTEMS].
/// If a second copy exists in a scene it destroys itself, so it is safe to
/// leave a manager accidentally placed in a level.
/// </summary>
public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T s_instance;

    /// <summary>
    /// Cached accessor. If the cache was cleared (for example a script reload
    /// during Play Mode), it re-finds a live manager instead of returning null
    /// while the scene object still exists.
    /// </summary>
    public static T Instance
    {
        get
        {
            if (s_instance == null)
                s_instance = Object.FindAnyObjectByType<T>();

            return s_instance;
        }
        private set => s_instance = value;
    }

    public static bool Exists => Instance != null;

    /// <summary>
    /// Clears the static reference. Called from each manager's
    /// SubsystemRegistration hook so Enter Play Mode without Domain Reload
    /// cannot leave a destroyed instance behind.
    /// </summary>
    protected static void ResetInstance()
    {
        s_instance = null;
    }

    protected virtual void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this as T;
    }

    protected virtual void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
