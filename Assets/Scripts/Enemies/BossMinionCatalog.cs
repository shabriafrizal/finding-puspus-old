using UnityEngine;

/// <summary>
/// Prefab list the final boss summons from. The asset lives at
/// <c>Assets/Resources/Boss/BossMinionCatalog.asset</c>, so the runtime spawner
/// can load the enemy prefabs by name without moving them into Resources or
/// duplicating them.
/// </summary>
[CreateAssetMenu(fileName = "BossMinionCatalog", menuName = "Roguelike/Boss Minion Catalog")]
public class BossMinionCatalog : ScriptableObject
{
    public const string ResourcePath = "Boss/BossMinionCatalog";

    [Tooltip("Enemy prefabs the boss can summon; one is picked at random per summon.")]
    [SerializeField] private EnemyBase[] minionPrefabs;

    public bool HasPrefabs => minionPrefabs != null && minionPrefabs.Length > 0;

    /// <summary>Returns a random prefab component, or null when the catalog is empty.</summary>
    public EnemyBase GetRandomPrefab()
    {
        if (!HasPrefabs)
            return null;

        return minionPrefabs[Random.Range(0, minionPrefabs.Length)];
    }
}
