using System;
using UnityEngine;

/// <summary>
/// One global "a killable target died" broadcast. Kill rewards subscribe here
/// instead of scanning the scene, so runtime-spawned enemies (the boss) count too.
/// </summary>
public static class KillEvents
{
    public static event Action EnemyKilled;

    public static void RaiseEnemyKilled()
    {
        EnemyKilled?.Invoke();
    }

    /// <summary>Play Mode can run without a domain reload; drop stale subscribers.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        EnemyKilled = null;
    }
}
