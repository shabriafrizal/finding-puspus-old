using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Generates a self-contained roguelike charge-shooter level:
/// upgrade assets, projectile/player prefabs, the Level_01 arena and its UI.
/// </summary>
internal static class RoguelikeDemoBuilder
{
    public const string ScenePath = "Assets/Scenes/Level_01.unity";
    public const string PlayerPrefabPath = "Assets/Prefabs/Player/RoguelikePlayer.prefab";
    public const string ProjectilePrefabPath = "Assets/Prefabs/Projectiles/Projectile.prefab";
    public const string UpgradesFolder = "Assets/ScriptableObjects/Upgrades";

    [MenuItem("Tools/Roguelike Kit/Build Level 01 (Roguelike)", false, 0)]
    public static void BuildFromMenu()
    {
        BuildAll();
    }

    [MenuItem("Tools/Roguelike Kit/Open Level 01", false, 1)]
    public static void OpenTestScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogWarning("[Roguelike] Level_01 does not exist yet. Run Build Level 01 first.");
            return;
        }

        EditorSceneManager.OpenScene(ScenePath);
    }

    /// <summary>
    /// Adds world-space enemy health bars to any TrainingDummy or EnemyBase
    /// archetype in the open scene that does not have one yet. Safe to run
    /// repeatedly.
    /// </summary>
    [MenuItem("Tools/Roguelike Kit/Add Enemy Health Bars", false, 2)]
    public static void AddEnemyHealthBarsToOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Roguelike] Exit Play Mode before adding enemy health bars.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogWarning("[Roguelike] Open a saved scene before adding enemy health bars.");
            return;
        }

        int added = AddEnemyHealthBarsToScene(scene);
        Debug.Log($"[Roguelike] Added {added} enemy health bar(s) to {scene.name}.");
    }

    /// <summary>Batch entry point used to update the generated Level_01 scene.</summary>
    public static void AddEnemyHealthBarsToLevel01()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogWarning("[Roguelike] Level_01 does not exist yet.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        int added = AddEnemyHealthBarsToScene(scene);

        if (added > 0)
            EditorSceneManager.SaveScene(scene);

        Debug.Log($"[Roguelike] Added {added} enemy health bar(s) to {scene.name}.");
    }

    private static int AddEnemyHealthBarsToScene(Scene scene)
    {
        TrainingDummy[] dummies = Object.FindObjectsByType<TrainingDummy>();
        int added = 0;

        foreach (TrainingDummy dummy in dummies)
        {
            if (dummy.GetComponentInChildren<EnemyHealthBarUI>(true) != null)
                continue;

            EnemyHealthBarUI bar = CreateEnemyHealthBar(dummy);
            if (bar == null)
                continue;

            Undo.RegisterCreatedObjectUndo(bar.gameObject, "Add Enemy Health Bars");
            added++;
        }

        EnemyBase[] enemies = Object.FindObjectsByType<EnemyBase>();
        foreach (EnemyBase enemy in enemies)
        {
            if (enemy.GetComponentInChildren<EnemyHealthBarUI>(true) != null)
                continue;

            EnemyHealthBarUI bar = CreateEnemyHealthBar(enemy);
            if (bar == null)
                continue;

            Undo.RegisterCreatedObjectUndo(bar.gameObject, "Add Enemy Health Bars");
            added++;
        }

        if (added > 0)
            EditorSceneManager.MarkSceneDirty(scene);

        return added;
    }

    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Roguelike] Exit Play Mode before building the test scene.");
            return;
        }

        JamSetupUtils.EnsureFolder("Assets/Prefabs/Player");
        JamSetupUtils.EnsureFolder("Assets/Prefabs/Projectiles");
        JamSetupUtils.EnsureFolder("Assets/Scenes");
        JamSetupUtils.EnsureFolder(UpgradesFolder);

        List<UpgradeData> upgrades = CreateOrLoadUpgrades();
        GameObject projectilePrefab = CreateOrLoadProjectilePrefab();
        GameObject playerPrefab = CreateOrLoadPlayerPrefab(projectilePrefab);
        CreateOrLoadScene(playerPrefab, projectilePrefab, upgrades);
        EnsureBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Roguelike] Level_01 ready: open Assets/Scenes/Level_01.unity and press Play.");
    }

    // ------------------------------------------------------------------
    // Upgrade assets
    // ------------------------------------------------------------------

    private static List<UpgradeData> CreateOrLoadUpgrades()
    {
        var definitions = new (string file, string name, string description, UpgradeCategory category,
            StatType stat, float bonus, string ability)[]
        {
            ("Upgrade_MaxHealth", "+15% Max Health", "Increase maximum health by 15% and heal the gained amount.",
                UpgradeCategory.Stat, StatType.MaxHealth, 0.15f, ""),
            ("Upgrade_AttackDamage", "+10% Attack Damage", "All shots deal 10% more damage.",
                UpgradeCategory.Stat, StatType.AttackDamage, 0.10f, ""),
            ("Upgrade_MoveSpeed", "+10% Move Speed", "Move 10% faster.",
                UpgradeCategory.Stat, StatType.MoveSpeed, 0.10f, ""),
            ("Upgrade_BulletSpeed", "+10% Bullet Speed", "Bullets travel 10% faster.",
                UpgradeCategory.Stat, StatType.BulletSpeed, 0.10f, ""),
            ("Upgrade_BulletSize", "+15% Bullet Size", "Bullets are 15% bigger.",
                UpgradeCategory.Stat, StatType.BulletSize, 0.15f, ""),
            ("Upgrade_CritRate", "+5% Crit Rate", "Critical hit chance +5% (flat). Base crit chance is 10%.",
                UpgradeCategory.Stat, StatType.CritRate, 0.05f, ""),
            ("Upgrade_CritDamage", "+20% Crit Damage", "Critical hits deal 20% more damage.",
                UpgradeCategory.Stat, StatType.CritDamage, 0.20f, ""),
            ("Upgrade_Dash", "Dash", "Dash in one direction.",
                UpgradeCategory.Active, StatType.MoveSpeed, 0f, "Dash"),
            ("Upgrade_BubbleShield", "Bubble Shield", "Cover the next hit.",
                UpgradeCategory.Active, StatType.MoveSpeed, 0f, "BubbleShield"),
            ("Upgrade_MultiShot", "Multi Shot", "Fire 2 bullets per shot.",
                UpgradeCategory.Active, StatType.MoveSpeed, 0f, "MultiShot")
        };

        Sprite icon = JamSetupUtils.GetOrCreatePlaceholderSprite();
        var upgrades = new List<UpgradeData>();

        foreach (var definition in definitions)
        {
            string folder = $"{UpgradesFolder}/{CategoryFolder(definition.category)}";
            JamSetupUtils.EnsureFolder(folder);

            string path = $"{folder}/{definition.file}.asset";
            UpgradeData upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
            bool isNew = upgrade == null;

            if (isNew)
                upgrade = ScriptableObject.CreateInstance<UpgradeData>();

            // Keep existing assets in sync with the definitions so stale
            // names/bonuses from older builds are corrected.
            upgrade.upgradeName = definition.name;
            upgrade.description = definition.description;
            if (upgrade.icon == null)
                upgrade.icon = icon;
            upgrade.category = definition.category;
            upgrade.statType = definition.stat;
            upgrade.percentBonus = definition.bonus;
            upgrade.abilityID = definition.ability;

            if (isNew)
                AssetDatabase.CreateAsset(upgrade, path);
            else
                EditorUtility.SetDirty(upgrade);

            upgrades.Add(upgrade);
        }

        return upgrades;
    }

    /// <summary>Mirrors the UpgradeCategory names used by the asset folders.</summary>
    private static string CategoryFolder(UpgradeCategory category)
    {
        switch (category)
        {
            case UpgradeCategory.Active: return "Active";
            default: return "Stats";
        }
    }

    // ------------------------------------------------------------------
    // Prefabs
    // ------------------------------------------------------------------

    private static GameObject CreateOrLoadProjectilePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefabPath);
        if (existing != null)
            return existing;

        Scene previousScene;
        bool createdTemporaryScene;
        Scene workScene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            GameObject root = new GameObject("Projectile");
            root.transform.localScale = Vector3.one * 0.22f;

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
            renderer.color = new Color(1f, 0.85f, 0.30f, 1f);
            renderer.sortingOrder = 5;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            collider.isTrigger = true;

            root.AddComponent<Projectile>();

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

    private static GameObject CreateOrLoadPlayerPrefab(GameObject projectilePrefab)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (existing != null)
            return existing;

        Scene previousScene;
        bool createdTemporaryScene;
        Scene workScene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            GameObject root = new GameObject("RoguelikePlayer");
            root.tag = "Player";
            root.transform.localScale = Vector3.one * 0.9f;

            SpriteRenderer characterSprite = root.AddComponent<SpriteRenderer>();
            characterSprite.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
            characterSprite.color = new Color(0.30f, 0.88f, 0.84f, 1f);
            characterSprite.sortingOrder = 10;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.45f;

            root.AddComponent<PlayerInputReader>();
            PlayerStats stats = root.AddComponent<PlayerStats>();
            PlayerTopDownMovement movement = root.AddComponent<PlayerTopDownMovement>();
            PlayerChargeShooter shooter = root.AddComponent<PlayerChargeShooter>();

            JamSetupUtils.SetFloatField(stats, "baseMaxHealth", 100f);
            JamSetupUtils.SetFloatField(stats, "baseAttackDamage", 10f);
            JamSetupUtils.SetFloatField(stats, "baseMoveSpeed", 6f);
            JamSetupUtils.SetFloatField(stats, "baseBulletSpeed", 12f);
            JamSetupUtils.SetFloatField(stats, "baseBulletSize", 1f);
            JamSetupUtils.SetFloatField(stats, "baseCritRate", 0.10f);
            JamSetupUtils.SetFloatField(stats, "baseCritDamage", 1.5f);

            GameObject aimPivot = new GameObject("AimPivot");
            aimPivot.transform.SetParent(root.transform, false);
            aimPivot.transform.localPosition = Vector3.zero;

            GameObject gun = new GameObject("Gun");
            gun.transform.SetParent(aimPivot.transform, false);
            gun.transform.localPosition = new Vector3(0.45f, 0f, 0f);
            gun.transform.localScale = new Vector3(0.7f, 0.18f, 1f);

            SpriteRenderer gunRenderer = gun.AddComponent<SpriteRenderer>();
            gunRenderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
            gunRenderer.color = new Color(0.85f, 0.95f, 1f, 1f);
            gunRenderer.sortingOrder = 11;

            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(aimPivot.transform, false);
            firePoint.transform.localPosition = new Vector3(0.85f, 0f, 0f);

            JamSetupUtils.SetObjectField(movement, "characterSprite", characterSprite);
            JamSetupUtils.SetObjectField(movement, "aimPivot", aimPivot.transform);
            JamSetupUtils.SetObjectField(shooter, "firePoint", firePoint.transform);
            JamSetupUtils.SetObjectField(shooter, "projectilePrefab", projectilePrefab.GetComponent<Projectile>());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally
        {
            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    // ------------------------------------------------------------------
    // Scene
    // ------------------------------------------------------------------

    private static void CreateOrLoadScene(
        GameObject playerPrefab,
        GameObject projectilePrefab,
        List<UpgradeData> upgrades)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            return;

        Scene previousScene;
        bool createdTemporaryScene;
        Scene scene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            CreateCamera();
            CreateGlobalLight();
            CreateArena();

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(0f, -2f, 0f);

            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerChargeShooter shooter = player.GetComponent<PlayerChargeShooter>();
            PlayerTopDownMovement movement = player.GetComponent<PlayerTopDownMovement>();

            TrainingDummy dummyA = CreateDummy("Dummy A", new Vector2(-4f, 2f));
            TrainingDummy dummyB = CreateDummy("Dummy B", new Vector2(0f, 3.2f));
            TrainingDummy dummyC = CreateDummy("Dummy C", new Vector2(4f, 2f));

            CreateUI(stats, shooter, movement, new[] { dummyA, dummyB, dummyC }, upgrades);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Roguelike] Created Assets/Scenes/Level_01.unity.");
        }
        finally
        {
            JamSetupUtils.EndWorkScene(scene, previousScene, createdTemporaryScene);
        }
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.05f, 0.06f, 0.09f, 1f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;

        if (cameraObject.GetComponent<UniversalAdditionalCameraData>() == null)
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
    }

    private static void CreateGlobalLight()
    {
        GameObject lightObject = new GameObject("Global Light 2D");
        Light2D light2D = lightObject.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Global;
        light2D.intensity = 1f;
        light2D.color = Color.white;
    }

    private static void CreateArena()
    {
        CreateArenaBlock("Floor", new Vector2(0f, 0f), new Vector2(22f, 14f),
            new Color(0.10f, 0.11f, 0.16f, 1f), sortingOrder: -10, addCollider: false);

        Color wallColor = new Color(0.16f, 0.18f, 0.26f, 1f);
        CreateArenaBlock("Wall Left", new Vector2(-11f, 0f), new Vector2(1f, 14f), wallColor, 0, true);
        CreateArenaBlock("Wall Right", new Vector2(11f, 0f), new Vector2(1f, 14f), wallColor, 0, true);
        CreateArenaBlock("Wall Top", new Vector2(0f, 7.5f), new Vector2(22f, 1f), wallColor, 0, true);
        CreateArenaBlock("Wall Bottom", new Vector2(0f, -7.5f), new Vector2(22f, 1f), wallColor, 0, true);
    }

    private static GameObject CreateArenaBlock(
        string name,
        Vector2 position,
        Vector2 size,
        Color color,
        int sortingOrder,
        bool addCollider)
    {
        GameObject block = new GameObject(name);
        block.transform.position = position;
        block.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
        renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;

        if (addCollider)
        {
            BoxCollider2D collider = block.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
        }

        return block;
    }

    private static TrainingDummy CreateDummy(string name, Vector2 position)
    {
        GameObject dummyObject = new GameObject(name);
        dummyObject.transform.position = position;

        SpriteRenderer renderer = dummyObject.AddComponent<SpriteRenderer>();
        renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
        renderer.color = new Color(0.85f, 0.30f, 0.35f, 1f);
        renderer.sortingOrder = 3;

        BoxCollider2D collider = dummyObject.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
        collider.isTrigger = true;

        TrainingDummy dummy = dummyObject.AddComponent<TrainingDummy>();
        JamSetupUtils.SetObjectField(dummy, "body", renderer);
        JamSetupUtils.SetFloatField(dummy, "maxHealth", 25f);

        CreateEnemyHealthBar(dummy);
        return dummy;
    }

    /// <summary>
    /// Builds a small world-space canvas above an enemy. EnemyHealthBarUI
    /// keeps it aligned with the enemy and handles the damage/idle fade.
    /// </summary>
    private static EnemyHealthBarUI CreateEnemyHealthBar(TrainingDummy dummy)
    {
        return EnemyHealthBarUI.CreateWorldSpace(dummy, JamSetupUtils.GetOrCreatePlaceholderSprite(),
            JamSetupUtils.GetFont());
    }

    private static EnemyHealthBarUI CreateEnemyHealthBar(EnemyBase enemy)
    {
        return EnemyHealthBarUI.CreateWorldSpace(enemy, JamSetupUtils.GetOrCreatePlaceholderSprite(),
            JamSetupUtils.GetFont());
    }

    // ------------------------------------------------------------------
    // UI
    // ------------------------------------------------------------------

    private static void CreateUI(
        PlayerStats stats,
        PlayerChargeShooter shooter,
        PlayerTopDownMovement movement,
        TrainingDummy[] dummies,
        List<UpgradeData> upgrades)
    {
        GameObject canvas = JamSetupUtils.CreateCanvas("Canvas");
        GameFlowUI flow = canvas.AddComponent<GameFlowUI>();
        JamSetupUtils.SetStringField(flow, "firstLevelSceneName", "Level_01");
        JamSetupUtils.SetStringField(flow, "mainMenuSceneName", "MainMenu");

        // Floating enemy damage numbers. The system lazily creates its own
        // world-space canvas; placing it here keeps its styles serialized.
        canvas.AddComponent<FloatingDamageTextSystem>();

        GameObject hud = JamSetupUtils.CreateContainer(canvas.transform, "HUD");

        TextMeshProUGUI healthText = JamSetupUtils.CreateText(
            hud.transform, "HealthText", "HP: 100/100", 34, Color.white,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f),
            new Vector2(30f, -30f), new Vector2(480f, 50f), new Vector2(0f, 1f));
        Image healthFill = CreateBar(hud.transform, "HealthBar", new Vector2(0f, 1f),
            new Vector2(30f, -80f), new Vector2(480f, 16f), new Color(0.10f, 0.12f, 0.18f, 0.9f),
            1f, new Color(0.35f, 0.9f, 0.55f, 1f), new Vector2(0f, 1f));

        TextMeshProUGUI statsText = JamSetupUtils.CreateText(
            hud.transform, "StatsText", "", 22, new Color(0.8f, 0.85f, 0.95f, 1f),
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f),
            new Vector2(30f, -115f), new Vector2(900f, 36f), new Vector2(0f, 1f));

        Image chargeFill = CreateBar(hud.transform, "ChargeBar", new Vector2(0.5f, 0f),
            new Vector2(0f, 65f), new Vector2(420f, 22f), new Color(0.10f, 0.12f, 0.18f, 0.9f),
            0f, new Color(1f, 0.95f, 0.4f, 1f), new Vector2(0.5f, 0f));

        JamSetupUtils.CreateText(
            hud.transform, "ChargeLabel", "CHARGE", 20, new Color(0.85f, 0.9f, 1f, 0.8f),
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0f),
            new Vector2(-250f, 65f), new Vector2(100f, 30f), new Vector2(0.5f, 0f));

        JamSetupUtils.CreateText(
            hud.transform, "HintText", "WASD move   •   Hold LMB to charge   •   Release to fire",
            22, new Color(1f, 1f, 1f, 0.65f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(1200f, 36f),
            new Vector2(0.5f, 0f));

        Button winButton = JamSetupUtils.CreateButton(
            hud.transform, "WinStageButton", "Win Stage",
            new Vector2(1f, 0f), new Vector2(-170f, 65f), new Vector2(260f, 60f), 24);

        // Upgrade panel.
        GameObject upgradePanel = JamSetupUtils.CreatePanel(
            canvas.transform, "UpgradePanel", new Color(0.02f, 0.025f, 0.06f, 0.97f), false);

        JamSetupUtils.CreateText(
            upgradePanel.transform, "Title", "STAGE CLEAR", 64, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 330f), new Vector2(900f, 90f), new Vector2(0.5f, 0.5f), true);

        JamSetupUtils.CreateText(
            upgradePanel.transform, "Subtitle", "CHOOSE AN UPGRADE", 24,
            new Color(1f, 0.85f, 0.45f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(900f, 36f),
            new Vector2(0.5f, 0.5f));

        UpgradeCardUI[] cards =
        {
            CreateUpgradeCard(upgradePanel.transform, "Card_1", -380f),
            CreateUpgradeCard(upgradePanel.transform, "Card_2", 0f),
            CreateUpgradeCard(upgradePanel.transform, "Card_3", 380f)
        };

        StageUpgradeUI upgradeUI = canvas.AddComponent<StageUpgradeUI>();
        StageController stageController = canvas.AddComponent<StageController>();
        canvas.AddComponent<LevelBootstrap>();

        SerializedObject upgradeSerialized = new SerializedObject(upgradeUI);
        upgradeSerialized.FindProperty("playerStats").objectReferenceValue = stats;
        upgradeSerialized.FindProperty("panelRoot").objectReferenceValue = upgradePanel;

        SerializedProperty cardArray = upgradeSerialized.FindProperty("cardButtons");
        cardArray.arraySize = cards.Length;
        for (int i = 0; i < cards.Length; i++)
            cardArray.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];

        SerializedProperty pool = upgradeSerialized.FindProperty("upgradePool");
        pool.arraySize = upgrades.Count;
        for (int i = 0; i < upgrades.Count; i++)
            pool.GetArrayElementAtIndex(i).objectReferenceValue = upgrades[i];

        upgradeSerialized.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject stageSerialized = new SerializedObject(stageController);
        stageSerialized.FindProperty("upgradeUI").objectReferenceValue = upgradeUI;
        SerializedProperty dummyArray = stageSerialized.FindProperty("dummies");
        dummyArray.arraySize = dummies.Length;
        for (int i = 0; i < dummies.Length; i++)
            dummyArray.GetArrayElementAtIndex(i).objectReferenceValue = dummies[i];
        stageSerialized.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(winButton.onClick, stageController.ForceWinStage);

        CreatePauseAndGameOverUI(canvas, hud, flow, out GameObject pausePanel, out GameObject gameOverPanel);

        SceneUIManager sceneUI = canvas.AddComponent<SceneUIManager>();
        JamSetupUtils.SetObjectField(sceneUI, "hudPanel", hud);
        JamSetupUtils.SetObjectField(sceneUI, "pausePanel", pausePanel);
        JamSetupUtils.SetObjectField(sceneUI, "gameOverPanel", gameOverPanel);

        PlayerStatsUI statsUI = hud.AddComponent<PlayerStatsUI>();
        JamSetupUtils.SetObjectField(statsUI, "playerStats", stats);
        JamSetupUtils.SetObjectField(statsUI, "healthText", healthText);
        JamSetupUtils.SetObjectField(statsUI, "healthFill", healthFill);

        StatsDebugUI statsDebug = hud.AddComponent<StatsDebugUI>();
        JamSetupUtils.SetObjectField(statsDebug, "stats", stats);
        JamSetupUtils.SetObjectField(statsDebug, "statsText", statsText);

        ChargeBarUI chargeUI = hud.AddComponent<ChargeBarUI>();
        JamSetupUtils.SetObjectField(chargeUI, "shooter", shooter);
        JamSetupUtils.SetObjectField(chargeUI, "fill", chargeFill);

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        eventSystem.AddComponent<InputSystemUIInputModule>();
    }

    private static void CreatePauseAndGameOverUI(
        GameObject canvas,
        GameObject hud,
        GameFlowUI flow,
        out GameObject pausePanel,
        out GameObject gameOverPanel)
    {
        // HUD pause button (top-right).
        Button pauseButton = JamSetupUtils.CreateButton(
            hud.transform, "PauseButton", "Pause (Esc)",
            new Vector2(1f, 1f), new Vector2(-130f, -100f), new Vector2(200f, 54f), 22);
        UnityEventTools.AddPersistentListener(pauseButton.onClick, flow.PauseGame);

        // Pause / options panel.
        pausePanel = JamSetupUtils.CreatePanel(
            canvas.transform, "PausePanel", new Color(0.02f, 0.025f, 0.06f, 0.95f), false);

        JamSetupUtils.CreateText(
            pausePanel.transform, "Title", "PAUSED", 64, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 330f), new Vector2(700f, 90f), new Vector2(0.5f, 0.5f), true);

        JamSetupUtils.CreateText(
            pausePanel.transform, "Subtitle", "ESC resumes   •   options save automatically",
            22, new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(900f, 34f),
            new Vector2(0.5f, 0.5f));

        Button resume = JamSetupUtils.CreateButton(
            pausePanel.transform, "ResumeButton", "Resume",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(resume.onClick, flow.ResumeGame);

        Button restart = JamSetupUtils.CreateButton(
            pausePanel.transform, "RestartButton", "Restart Level",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 85f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(restart.onClick, flow.RestartLevel);

        Button menu = JamSetupUtils.CreateButton(
            pausePanel.transform, "MainMenuButton", "Main Menu",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(menu.onClick, flow.LoadMainMenu);

        JamSetupUtils.CreateText(
            pausePanel.transform, "MasterLabel", "Master", 26, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
            new Vector2(-220f, -130f), new Vector2(180f, 30f), new Vector2(0.5f, 0.5f));
        Slider masterSlider = JamSetupUtils.CreateSlider(
            pausePanel.transform, "MasterSlider", new Vector2(0.5f, 0.5f),
            new Vector2(90f, -130f), new Vector2(420f, 26f));

        JamSetupUtils.CreateText(
            pausePanel.transform, "BgmLabel", "Music", 26, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
            new Vector2(-220f, -185f), new Vector2(180f, 30f), new Vector2(0.5f, 0.5f));
        Slider bgmSlider = JamSetupUtils.CreateSlider(
            pausePanel.transform, "BgmSlider", new Vector2(0.5f, 0.5f),
            new Vector2(90f, -185f), new Vector2(420f, 26f));

        JamSetupUtils.CreateText(
            pausePanel.transform, "SfxLabel", "SFX", 26, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
            new Vector2(-220f, -240f), new Vector2(180f, 30f), new Vector2(0.5f, 0.5f));
        Slider sfxSlider = JamSetupUtils.CreateSlider(
            pausePanel.transform, "SfxSlider", new Vector2(0.5f, 0.5f),
            new Vector2(90f, -240f), new Vector2(420f, 26f));

        Toggle fullscreenToggle = JamSetupUtils.CreateToggle(
            pausePanel.transform, "FullscreenToggle", "Fullscreen",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -315f));

        OptionsUI optionsUI = pausePanel.AddComponent<OptionsUI>();
        JamSetupUtils.SetObjectField(optionsUI, "masterSlider", masterSlider);
        JamSetupUtils.SetObjectField(optionsUI, "bgmSlider", bgmSlider);
        JamSetupUtils.SetObjectField(optionsUI, "sfxSlider", sfxSlider);
        JamSetupUtils.SetObjectField(optionsUI, "fullscreenToggle", fullscreenToggle);

        // Game over panel.
        gameOverPanel = JamSetupUtils.CreatePanel(
            canvas.transform, "GameOverPanel", new Color(0.10f, 0.02f, 0.03f, 0.95f), false);

        JamSetupUtils.CreateText(
            gameOverPanel.transform, "Title", "GAME OVER", 72, new Color(1f, 0.45f, 0.45f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 180f), new Vector2(900f, 100f), new Vector2(0.5f, 0.5f), true);

        Button retry = JamSetupUtils.CreateButton(
            gameOverPanel.transform, "RetryButton", "Retry",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(retry.onClick, flow.RestartLevel);

        Button gameOverMenu = JamSetupUtils.CreateButton(
            gameOverPanel.transform, "MainMenuButton", "Main Menu",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(gameOverMenu.onClick, flow.LoadMainMenu);
    }

    private static UpgradeCardUI CreateUpgradeCard(Transform parent, string name, float x)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        card.transform.SetParent(parent, false);

        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -30f);
        rect.sizeDelta = new Vector2(340f, 430f);

        Image background = card.GetComponent<Image>();
        background.sprite = JamSetupUtils.GetBuiltinUISprite("UISprite");
        background.type = Image.Type.Sliced;
        background.color = new Color(0.10f, 0.13f, 0.22f, 1f);

        Button button = card.GetComponent<Button>();
        button.targetGraphic = background;

        TextMeshProUGUI title = JamSetupUtils.CreateText(
            card.transform, "Title", "", 28, Color.white, TextAlignmentOptions.Center,
            new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(300f, 70f),
            new Vector2(0.5f, 1f), true);

        TextMeshProUGUI category = JamSetupUtils.CreateText(
            card.transform, "Category", "", 19, new Color(1f, 0.82f, 0.35f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 1f),
            new Vector2(0f, -100f), new Vector2(300f, 30f), new Vector2(0.5f, 1f));

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(card.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0f, 42f);
        iconRect.sizeDelta = new Vector2(88f, 88f);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
        iconImage.color = Color.white;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        TextMeshProUGUI description = JamSetupUtils.CreateText(
            card.transform, "Description", "", 20, new Color(0.85f, 0.88f, 0.95f),
            TextAlignmentOptions.Top, new Vector2(0.5f, 0.5f),
            new Vector2(0f, -100f), new Vector2(300f, 140f), new Vector2(0.5f, 0.5f));

        JamSetupUtils.CreateText(
            card.transform, "Footer", "CLICK TO SELECT", 17, new Color(1f, 0.85f, 0.45f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 0f),
            new Vector2(0f, 22f), new Vector2(300f, 28f), new Vector2(0.5f, 0f));

        UpgradeCardUI cardUI = card.AddComponent<UpgradeCardUI>();
        JamSetupUtils.SetObjectField(cardUI, "titleText", title);
        JamSetupUtils.SetObjectField(cardUI, "categoryText", category);
        JamSetupUtils.SetObjectField(cardUI, "descriptionText", description);
        JamSetupUtils.SetObjectField(cardUI, "iconImage", iconImage);
        JamSetupUtils.SetObjectField(cardUI, "button", button);

        return cardUI;
    }

    private static Image CreateBar(
        Transform parent,
        string name,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size,
        Color backgroundColor,
        float initialFill,
        Color fillColor,
        Vector2 pivot)
    {
        GameObject bar = new GameObject(name, typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(parent, false);

        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image background = bar.GetComponent<Image>();
        background.color = backgroundColor;
        background.raycastTarget = false;

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(bar.transform, false);
        JamSetupUtils.Stretch(fillObject.GetComponent<RectTransform>());

        Image fill = fillObject.GetComponent<Image>();
        fill.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = initialFill;
        fill.color = fillColor;
        fill.raycastTarget = false;

        return fill;
    }

    // ------------------------------------------------------------------
    // Build settings
    // ------------------------------------------------------------------

    private static void EnsureBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes
            .Where(scene => scene != null && !string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            .ToList();

        bool alreadyPresent = scenes.Any(scene => scene.path == ScenePath);
        if (!alreadyPresent)
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
