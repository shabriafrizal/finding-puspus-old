using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// One-click authoring for the 2D enemy AI kit. Creates:
/// <list type="bullet">
/// <item>the Player / Enemy / Obstacle user layers,</item>
/// <item>the three EnemyStatsSO assets with balanced sample values,</item>
/// <item>EnemyProjectile.prefab, EnemyBase.prefab and the Melee / Ranged / Tanker variants.</item>
/// </list>
/// Existing assets are never overwritten, so the menu is safe to re-run after tuning.
/// </summary>
public static class EnemyAISetup
{
    public const string StatsFolder = "Assets/ScriptableObjects/Enemies";
    public const string PrefabsFolder = "Assets/Prefabs/Enemies";
    public const string BasePrefabPath = PrefabsFolder + "/EnemyBase.prefab";
    public const string MeleePrefabPath = PrefabsFolder + "/EnemyMelee.prefab";
    public const string RangedPrefabPath = PrefabsFolder + "/EnemyRanged.prefab";
    public const string TankerPrefabPath = PrefabsFolder + "/EnemyTanker.prefab";
    public const string ProjectilePrefabPath = PrefabsFolder + "/EnemyProjectile.prefab";

    private const string PlayerPrefabPath = "Assets/Prefabs/Player/RoguelikePlayer.prefab";
    private const string LevelScenePath = "Assets/Scenes/Level_01.unity";

    private const string PlayerLayerName = "Player";
    private const string EnemyLayerName = "Enemy";
    private const string ObstacleLayerName = "Obstacle";

    private const int PreferredPlayerLayer = 8;
    private const int PreferredEnemyLayer = 9;
    private const int PreferredObstacleLayer = 10;

    [MenuItem("Tools/Roguelike Kit/Install Enemy AI", false, 4)]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[EnemyAI] Exit Play Mode before installing the enemy AI kit.");
            return;
        }

        int playerLayer = EnsureLayer(PlayerLayerName, PreferredPlayerLayer);
        int enemyLayer = EnsureLayer(EnemyLayerName, PreferredEnemyLayer);
        int obstacleLayer = EnsureLayer(ObstacleLayerName, PreferredObstacleLayer);

        if (playerLayer < 0 || enemyLayer < 0 || obstacleLayer < 0)
        {
            Debug.LogError("[EnemyAI] Could not reserve the Player / Enemy / Obstacle layers. " +
                           "Add them manually in Project Settings > Tags and Layers, then run again.");
            return;
        }

        JamSetupUtils.EnsureFolder(StatsFolder);
        JamSetupUtils.EnsureFolder(PrefabsFolder);

        EnemyStatsSO meleeStats = EnsureStats("EnemyStats_Melee", 40f, 2.8f, 6f, 7f, 1.1f, 8f, 1.1f, 3f, 0.15f, 1f);
        EnemyStatsSO rangedStats = EnsureStats("EnemyStats_Ranged", 25f, 2.0f, 7f, 8f, 6f, 6f, 1.8f, 2f, 0.1f, 0.85f);
        EnemyStatsSO tankerStats = EnsureStats("EnemyStats_Tanker", 150f, 1.2f, 5f, 7f, 1.8f, 18f, 2.8f, 1.5f, 0.65f, 2.5f);

        int playerMask = 1 << playerLayer;
        int enemyMask = 1 << enemyLayer;
        int obstacleMask = 1 << obstacleLayer;
        int projectileMask = playerMask | obstacleMask;

        GameObject projectilePrefab = EnsureProjectilePrefab(projectileMask);
        GameObject basePrefab = EnsureBasePrefab(enemyLayer);
        EnsureMeleeVariant(basePrefab, meleeStats, enemyMask, obstacleMask);
        EnsureRangedVariant(basePrefab, rangedStats, projectilePrefab, enemyMask, obstacleMask, projectileMask);
        EnsureTankerVariant(basePrefab, tankerStats, enemyMask, obstacleMask, playerMask);

        ConfigurePlayerPrefabLayer(playerLayer);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[EnemyAI] Installed layers, 3 stat assets and 5 prefabs. " +
                  "Place the variants under Gameplay/Enemies in Level_01. " +
                  "Run Tools > Roguelike Kit > Configure Enemy Layers In Level 01 to assign wall layers.");
    }

    /// <summary>
    /// Assigns the Obstacle layer to wall objects and the Player layer to the
    /// Level_01 player instance. Only saves when something changed.
    /// </summary>
    [MenuItem("Tools/Roguelike Kit/Configure Enemy Layers In Level 01", false, 5)]
    public static void ConfigureLevelLayers()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[EnemyAI] Exit Play Mode before configuring level layers.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenePath) == null)
        {
            Debug.LogWarning("[EnemyAI] Level_01 was not found.");
            return;
        }

        int playerLayer = EnsureLayer(PlayerLayerName, PreferredPlayerLayer);
        int obstacleLayer = EnsureLayer(ObstacleLayerName, PreferredObstacleLayer);

        if (playerLayer < 0 || obstacleLayer < 0)
            return;

        Scene scene = EditorSceneManager.OpenScene(LevelScenePath);
        int changed = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (!child.name.StartsWith("Wall"))
                    continue;

                if (child.GetComponent<Collider2D>() == null || child.gameObject.layer == obstacleLayer)
                    continue;

                child.gameObject.layer = obstacleLayer;
                changed++;
            }
        }

        PlayerStats player = Object.FindAnyObjectByType<PlayerStats>(FindObjectsInactive.Include);
        if (player != null && player.gameObject.layer != playerLayer)
        {
            player.gameObject.layer = playerLayer;
            changed++;
        }

        if (changed == 0)
        {
            Debug.Log("[EnemyAI] Level_01 layers are already configured.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[EnemyAI] Configured {changed} Level_01 object layer(s).");
    }

    // ------------------------------------------------------------------
    // Layers
    // ------------------------------------------------------------------

    private static int EnsureLayer(string layerName, int preferredIndex)
    {
        Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagerAssets == null || tagManagerAssets.Length == 0)
        {
            Debug.LogError("[EnemyAI] Could not load ProjectSettings/TagManager.asset.");
            return -1;
        }

        SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        if (layers == null || !layers.isArray)
        {
            Debug.LogError("[EnemyAI] TagManager.asset has no layers array.");
            return -1;
        }

        for (int i = 8; i < layers.arraySize; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                return i;
        }

        int target = preferredIndex;
        bool preferredAvailable = target >= 8 && target < layers.arraySize &&
                                  string.IsNullOrEmpty(layers.GetArrayElementAtIndex(target).stringValue);

        if (!preferredAvailable)
        {
            target = -1;
            for (int i = 8; i < layers.arraySize; i++)
            {
                if (!string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                    continue;

                target = i;
                break;
            }
        }

        if (target < 0)
        {
            Debug.LogError($"[EnemyAI] No free user layer for '{layerName}'.");
            return -1;
        }

        layers.GetArrayElementAtIndex(target).stringValue = layerName;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return target;
    }

    // ------------------------------------------------------------------
    // Stat assets
    // ------------------------------------------------------------------

    private static EnemyStatsSO EnsureStats(string fileName, float maxHealth, float moveSpeed,
        float detectionRadius, float alertBroadcastRadius, float attackRange,
        float attackDamage, float attackCooldown, float roamRadius, float knockbackResistance,
        float mass)
    {
        string path = $"{StatsFolder}/{fileName}.asset";
        EnemyStatsSO stats = AssetDatabase.LoadAssetAtPath<EnemyStatsSO>(path);

        if (stats != null)
            return stats;

        stats = ScriptableObject.CreateInstance<EnemyStatsSO>();
        stats.name = fileName;
        AssetDatabase.CreateAsset(stats, path);

        JamSetupUtils.SetFloatField(stats, "maxHealth", maxHealth);
        JamSetupUtils.SetFloatField(stats, "moveSpeed", moveSpeed);
        JamSetupUtils.SetFloatField(stats, "roamRadius", roamRadius);
        JamSetupUtils.SetFloatField(stats, "roamSpeedMultiplier", 0.45f);
        JamSetupUtils.SetFloatField(stats, "roamPause", 0.8f);
        JamSetupUtils.SetFloatField(stats, "detectionRadius", detectionRadius);
        JamSetupUtils.SetFloatField(stats, "alertBroadcastRadius", alertBroadcastRadius);
        JamSetupUtils.SetFloatField(stats, "attackRange", attackRange);
        JamSetupUtils.SetFloatField(stats, "attackDamage", attackDamage);
        JamSetupUtils.SetFloatField(stats, "attackCooldown", attackCooldown);
        JamSetupUtils.SetFloatField(stats, "mass", mass);
        JamSetupUtils.SetFloatField(stats, "knockbackResistance", knockbackResistance);

        EditorUtility.SetDirty(stats);
        return stats;
    }

    // ------------------------------------------------------------------
    // Prefabs
    // ------------------------------------------------------------------

    private static GameObject EnsureProjectilePrefab(int hitMask)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefabPath);
        if (existing != null)
            return existing;

        Scene previousScene;
        bool createdTemporaryScene;
        Scene workScene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            GameObject root = new GameObject("EnemyProjectile");
            root.layer = LayerMask.NameToLayer("Default");
            root.transform.localScale = Vector3.one * 0.16f;

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
            renderer.color = new Color(1f, 0.52f, 0.16f, 1f);
            renderer.sortingOrder = 180;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.linearDamping = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f; // 0.16 world scale => 0.08 m radius.
            collider.isTrigger = true;

            EnemyProjectile projectile = root.AddComponent<EnemyProjectile>();
            JamSetupUtils.SetIntField(projectile, "hitMask", hitMask);
            JamSetupUtils.SetFloatField(projectile, "defaultLifetime", 4f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ProjectilePrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally
        {
            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    private static GameObject EnsureBasePrefab(int enemyLayer)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
        if (existing != null)
            return existing;

        Scene previousScene;
        bool createdTemporaryScene;
        Scene workScene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            GameObject root = new GameObject("EnemyBase");
            root.layer = enemyLayer;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.linearDamping = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.4f;
            collider.isTrigger = false;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * 0.8f;

            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
            renderer.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            renderer.sortingOrder = 5;

            GameObject alertObject = new GameObject("AlertUI");
            alertObject.transform.SetParent(root.transform, false);
            EnemyAlertUI alertUI = alertObject.AddComponent<EnemyAlertUI>();

            GameObject canvasObject = new GameObject(
                "EnemyAlertCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(CanvasGroup));
            canvasObject.transform.SetParent(alertObject.transform, false);

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(64f, 64f);
            canvasRect.localScale = Vector3.one * 0.01f;
            canvasRect.localPosition = Vector3.zero;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 210;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            CanvasGroup group = canvasObject.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject iconObject = new GameObject(
                "AlertIcon",
                typeof(RectTransform),
                typeof(TextMeshProUGUI));
            iconObject.transform.SetParent(canvasObject.transform, false);

            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(64f, 64f);

            TextMeshProUGUI icon = iconObject.GetComponent<TextMeshProUGUI>();
            icon.font = JamSetupUtils.GetFont();
            icon.text = "!";
            icon.fontSize = 72f;
            icon.color = new Color(1f, 0.35f, 0.1f, 1f);
            icon.fontStyle = FontStyles.Bold;
            icon.alignment = TextAlignmentOptions.Center;
            icon.raycastTarget = false;
            icon.enableAutoSizing = false;

            JamSetupUtils.SetObjectField(alertUI, "canvasGroup", group);
            JamSetupUtils.SetObjectField(alertUI, "iconRoot", iconRect);
            JamSetupUtils.SetObjectField(alertUI, "iconText", icon);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BasePrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally
        {
            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    private static GameObject EnsureMeleeVariant(GameObject basePrefab, EnemyStatsSO stats,
        int enemyMask, int obstacleMask)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(MeleePrefabPath);
        if (existing != null)
            return existing;

        return BuildVariant(MeleePrefabPath, basePrefab, instance =>
        {
            EnemyMelee enemy = instance.AddComponent<EnemyMelee>();
            ConfigureEnemy(enemy, stats, enemyMask, obstacleMask);

            TintVisual(instance, new Color(0.88f, 0.25f, 0.28f, 1f), 0.85f);
            SetColliderRadius(instance, 0.40f);
            WireAlert(instance, enemy);
            return enemy;
        });
    }

    private static GameObject EnsureRangedVariant(GameObject basePrefab, EnemyStatsSO stats,
        GameObject projectilePrefab, int enemyMask, int obstacleMask, int projectileMask)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(RangedPrefabPath);
        if (existing != null)
            return existing;

        return BuildVariant(RangedPrefabPath, basePrefab, instance =>
        {
            EnemyRanged enemy = instance.AddComponent<EnemyRanged>();
            ConfigureEnemy(enemy, stats, enemyMask, obstacleMask);

            TintVisual(instance, new Color(0.66f, 0.42f, 0.96f, 1f), 0.72f);
            SetColliderRadius(instance, 0.32f);

            Transform visual = instance.transform.Find("Visual");
            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(visual != null ? visual : instance.transform, false);
            firePoint.transform.localPosition = new Vector3(0.7f, 0f, 0f);

            JamSetupUtils.SetObjectField(enemy, "firePoint", firePoint.transform);
            JamSetupUtils.SetObjectField(enemy, "projectilePrefab",
                projectilePrefab.GetComponent<EnemyProjectile>());
            JamSetupUtils.SetIntField(enemy, "projectileHitMask", projectileMask);

            WireAlert(instance, enemy);
            return enemy;
        });
    }

    private static GameObject EnsureTankerVariant(GameObject basePrefab, EnemyStatsSO stats,
        int enemyMask, int obstacleMask, int playerMask)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(TankerPrefabPath);
        if (existing != null)
            return existing;

        return BuildVariant(TankerPrefabPath, basePrefab, instance =>
        {
            EnemyTanker enemy = instance.AddComponent<EnemyTanker>();
            ConfigureEnemy(enemy, stats, enemyMask, obstacleMask);

            TintVisual(instance, new Color(0.28f, 0.42f, 0.75f, 1f), 1.25f);
            SetColliderRadius(instance, 0.58f);

            JamSetupUtils.SetIntField(enemy, "slamTargetMask", playerMask);
            JamSetupUtils.SetFloatField(enemy, "windUpDuration", 0.7f);
            JamSetupUtils.SetFloatField(enemy, "slamRadius", 2.2f);
            JamSetupUtils.SetFloatField(enemy, "knockbackDistance", 2.5f);
            JamSetupUtils.SetFloatField(enemy, "knockbackDuration", 0.18f);

            WireAlert(instance, enemy);
            return enemy;
        });
    }

    private static GameObject BuildVariant(string path, GameObject basePrefab,
        System.Func<GameObject, EnemyBase> configure)
    {
        Scene previousScene;
        bool createdTemporaryScene;
        Scene workScene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = Path.GetFileNameWithoutExtension(path);
            instance.transform.position = Vector3.zero;

            EnemyBase enemy = configure(instance);
            if (enemy == null)
            {
                Debug.LogError($"[EnemyAI] Failed to configure {path}.");
                Object.DestroyImmediate(instance);
                return null;
            }

            GameObject variant = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();

            if (PrefabUtility.GetPrefabAssetType(variant) != PrefabAssetType.Variant)
            {
                Debug.LogWarning($"[EnemyAI] {path} was saved as a regular prefab, not a variant. " +
                                 "Check the base prefab link in the Prefab Mode.");
            }

            return variant;
        }
        finally
        {
            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    private static void ConfigureEnemy(EnemyBase enemy, EnemyStatsSO stats, int enemyMask, int obstacleMask)
    {
        JamSetupUtils.SetObjectField(enemy, "stats", stats);
        JamSetupUtils.SetIntField(enemy, "enemyLayerMask", enemyMask);
        JamSetupUtils.SetIntField(enemy, "obstacleLayerMask", obstacleMask);

        Transform visual = enemy.transform.Find("Visual");
        if (visual != null)
            JamSetupUtils.SetObjectField(enemy, "visualRoot", visual);
    }

    private static void TintVisual(GameObject instance, Color color, float scale)
    {
        Transform visual = instance.transform.Find("Visual");
        if (visual == null)
            return;

        visual.localScale = Vector3.one * scale;

        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.color = color;
    }

    private static void SetColliderRadius(GameObject instance, float radius)
    {
        CircleCollider2D collider = instance.GetComponent<CircleCollider2D>();
        if (collider != null)
            collider.radius = radius;
    }

    private static void WireAlert(GameObject instance, EnemyBase enemy)
    {
        EnemyAlertUI alert = instance.GetComponentInChildren<EnemyAlertUI>(true);
        if (alert != null)
            JamSetupUtils.SetObjectField(alert, "enemy", enemy);
    }

    private static void ConfigurePlayerPrefabLayer(int playerLayer)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null)
            return;

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

        try
        {
            if (root.layer == playerLayer)
                return;

            root.layer = playerLayer;
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
