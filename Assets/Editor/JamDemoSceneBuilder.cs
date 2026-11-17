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
/// Builds Assets/Scenes/Level_01.unity: a small playable scene that proves the
/// whole state loop (Playing / Paused / GameOver / Victory / reload) using
/// the generated managers and UI.
/// </summary>
internal static class JamDemoSceneBuilder
{
    private static readonly Color GroundColor = new Color(0.18f, 0.20f, 0.27f, 1f);
    private static readonly Color PlatformColor = new Color(0.25f, 0.30f, 0.42f, 1f);
    private static readonly Color HazardColor = new Color(0.90f, 0.25f, 0.28f, 1f);
    private static readonly Color GoalColor = new Color(0.30f, 0.85f, 0.45f, 1f);
    private static readonly Color PlayerColor = new Color(0.30f, 0.88f, 0.84f, 1f);

    public static void Build(AudioMixer mixer)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(JamStarterKitSetup.LevelScenePath) != null)
            return;

        Scene previousScene;
        bool createdTemporaryScene;
        Scene scene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            BuildContents();

            EditorSceneManager.SaveScene(scene, JamStarterKitSetup.LevelScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Jam] Created Assets/Scenes/Level_01.unity.");
        }
        finally
        {
            JamSetupUtils.EndWorkScene(scene, previousScene, createdTemporaryScene);
        }
    }

    private static void BuildContents()
    {
        CreateCamera();
        CreateGlobalLight();
        CreateLevelGeometry();

        GameObject playerPrefab = CreateOrLoadPlayerPrefab();
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.transform.position = new Vector3(-7f, -2.2f, 0f);

        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        CreateUI(playerHealth);
        CreateEventSystem();
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(1.5f, 0f, -10f);

        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.06f, 0.07f, 0.11f, 1f);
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

    private static void CreateLevelGeometry()
    {
        CreateBlock("Ground", new Vector2(0f, -3.2f), new Vector2(30f, 1f), GroundColor);
        CreateBlock("Platform A", new Vector2(-2f, -1.1f), new Vector2(5f, 0.4f), PlatformColor);
        CreateBlock("Platform B", new Vector2(4f, 0.4f), new Vector2(4f, 0.4f), PlatformColor);
        CreateBlock("Platform C", new Vector2(8.5f, -1.2f), new Vector2(3f, 0.4f), PlatformColor);

        GameObject hazard = CreateBlock("Hazard", new Vector2(1.5f, -2.4f), new Vector2(2f, 0.6f), HazardColor);
        BoxCollider2D hazardCollider = hazard.GetComponent<BoxCollider2D>();
        hazardCollider.isTrigger = true;
        hazard.AddComponent<DamageOnTouch>();

        GameObject goal = CreateBlock("Goal", new Vector2(9.5f, -2.1f), new Vector2(1.2f, 1.2f), GoalColor);
        BoxCollider2D goalCollider = goal.GetComponent<BoxCollider2D>();
        goalCollider.isTrigger = true;
        goal.AddComponent<GoalZone>();
    }

    private static GameObject CreateBlock(string name, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
        renderer.color = color;

        BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;

        return go;
    }

    private static GameObject CreateOrLoadPlayerPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(JamStarterKitSetup.PlayerPrefabPath);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("Player");
        root.transform.localScale = Vector3.one * 0.9f;

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = JamSetupUtils.GetOrCreatePlaceholderSprite();
        renderer.color = PlayerColor;

        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 3f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;

        root.AddComponent<PlayerInputReader>();
        root.AddComponent<PlayerHealth>();
        PlayerMovement movement = root.AddComponent<PlayerMovement>();

        GameObject groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(root.transform, false);
        groundCheck.transform.localPosition = new Vector3(0f, -0.56f, 0f);

        JamSetupUtils.SetObjectField(movement, "groundCheck", groundCheck.transform);
        JamSetupUtils.SetFloatField(movement, "groundCheckRadius", 0.16f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, JamStarterKitSetup.PlayerPrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();

        Debug.Log("[Jam] Created Assets/Prefabs/Player/Player.prefab.");
        return prefab;
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        eventSystem.AddComponent<InputSystemUIInputModule>();
    }

    // ------------------------------------------------------------------
    // UI
    // ------------------------------------------------------------------

    private static void CreateUI(PlayerHealth playerHealth)
    {
        GameObject canvasObject = JamSetupUtils.CreateCanvas("Canvas");
        GameFlowUI flow = canvasObject.AddComponent<GameFlowUI>();
        canvasObject.AddComponent<DemoDebugButtons>();
        canvasObject.AddComponent<LevelBootstrap>();
        SceneUIManager sceneUI = canvasObject.AddComponent<SceneUIManager>();

        GameObject hud = JamSetupUtils.CreateContainer(canvasObject.transform, "HUD");
        GameObject pausePanel = JamSetupUtils.CreatePanel(canvasObject.transform, "PausePanel",
            new Color(0.02f, 0.025f, 0.06f, 0.94f), false);
        GameObject gameOverPanel = JamSetupUtils.CreatePanel(canvasObject.transform, "GameOverPanel",
            new Color(0.08f, 0.02f, 0.03f, 0.94f), false);
        GameObject victoryPanel = JamSetupUtils.CreatePanel(canvasObject.transform, "VictoryPanel",
            new Color(0.02f, 0.07f, 0.04f, 0.94f), false);

        TextMeshProUGUI healthText = BuildHud(hud, flow, canvasObject.GetComponent<DemoDebugButtons>());
        BuildPausePanel(pausePanel, flow, out Slider masterSlider, out Slider bgmSlider,
            out Slider sfxSlider, out Toggle fullscreenToggle);
        BuildGameOverPanel(gameOverPanel, flow);
        BuildVictoryPanel(victoryPanel, flow);

        PlayerHealthUI healthUI = hud.AddComponent<PlayerHealthUI>();
        JamSetupUtils.SetObjectField(healthUI, "playerHealth", playerHealth);
        JamSetupUtils.SetObjectField(healthUI, "healthText", healthText);

        OptionsUI optionsUI = pausePanel.AddComponent<OptionsUI>();
        JamSetupUtils.SetObjectField(optionsUI, "masterSlider", masterSlider);
        JamSetupUtils.SetObjectField(optionsUI, "bgmSlider", bgmSlider);
        JamSetupUtils.SetObjectField(optionsUI, "sfxSlider", sfxSlider);
        JamSetupUtils.SetObjectField(optionsUI, "fullscreenToggle", fullscreenToggle);

        JamSetupUtils.SetObjectField(sceneUI, "hudPanel", hud);
        JamSetupUtils.SetObjectField(sceneUI, "pausePanel", pausePanel);
        JamSetupUtils.SetObjectField(sceneUI, "gameOverPanel", gameOverPanel);
        JamSetupUtils.SetObjectField(sceneUI, "victoryPanel", victoryPanel);

        TextMeshProUGUI scoreText = hud.transform.Find("ScoreText").GetComponent<TextMeshProUGUI>();
        JamSetupUtils.SetObjectField(sceneUI, "scoreText", scoreText);
        JamSetupUtils.SetStringField(sceneUI, "scoreFormat", "Score: {0}");
        JamSetupUtils.SetStringField(flow, "firstLevelSceneName", "Level_01");
        JamSetupUtils.SetStringField(flow, "mainMenuSceneName", "MainMenu");
    }

    private static TextMeshProUGUI BuildHud(GameObject hud, GameFlowUI flow, DemoDebugButtons demo)
    {
        TextMeshProUGUI healthText = JamSetupUtils.CreateText(
            hud.transform, "HealthText", "HP: 3/3", 36, Color.white,
            TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f),
            new Vector2(30f, -30f), new Vector2(420f, 50f), new Vector2(0f, 1f));

        JamSetupUtils.CreateText(
            hud.transform, "ScoreText", "Score: 0", 36, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(1f, 1f),
            new Vector2(-30f, -30f), new Vector2(420f, 50f), new Vector2(1f, 1f));

        Button pauseButton = JamSetupUtils.CreateButton(
            hud.transform, "PauseButton", "Pause (Esc)",
            new Vector2(1f, 1f), new Vector2(-125f, -100f), new Vector2(190f, 54f), 24);
        UnityEventTools.AddPersistentListener(pauseButton.onClick, flow.PauseGame);

        JamSetupUtils.CreateText(
            hud.transform, "HintText", "A / D or arrows to move   •   Space to jump   •   Esc to pause",
            24, new Color(1f, 1f, 1f, 0.65f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(1200f, 40f),
            new Vector2(0.5f, 0f));

        Button damageButton = JamSetupUtils.CreateButton(
            hud.transform, "DebugDamage", "Test Damage",
            new Vector2(0.5f, 0f), new Vector2(-330f, 80f), new Vector2(300f, 56f), 24);
        UnityEventTools.AddIntPersistentListener(damageButton.onClick, demo.DamagePlayer, 1);

        Button scoreButton = JamSetupUtils.CreateButton(
            hud.transform, "DebugScore", "Score +10",
            new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(300f, 56f), 24);
        UnityEventTools.AddIntPersistentListener(scoreButton.onClick, demo.AddScore, 10);

        Button victoryButton = JamSetupUtils.CreateButton(
            hud.transform, "DebugVictory", "Test Victory",
            new Vector2(0.5f, 0f), new Vector2(330f, 80f), new Vector2(300f, 56f), 24);
        UnityEventTools.AddPersistentListener(victoryButton.onClick, demo.TriggerVictory);

        return healthText;
    }

    private static void BuildPausePanel(
        GameObject panel,
        GameFlowUI flow,
        out Slider masterSlider,
        out Slider bgmSlider,
        out Slider sfxSlider,
        out Toggle fullscreenToggle)
    {
        JamSetupUtils.CreateText(
            panel.transform, "Title", "PAUSED", 64, Color.white,
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 300f), new Vector2(700f, 90f), new Vector2(0.5f, 0.5f), true);

        Button resume = JamSetupUtils.CreateButton(
            panel.transform, "ResumeButton", "Resume",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(resume.onClick, flow.ResumeGame);

        Button restart = JamSetupUtils.CreateButton(
            panel.transform, "RestartButton", "Restart Level",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(restart.onClick, flow.RestartLevel);

        Button menu = JamSetupUtils.CreateButton(
            panel.transform, "MainMenuButton", "Main Menu",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(menu.onClick, flow.LoadMainMenu);

        JamSetupUtils.CreateText(
            panel.transform, "MasterLabel", "Master", 26, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
            new Vector2(-160f, -115f), new Vector2(180f, 30f), new Vector2(0.5f, 0.5f));
        masterSlider = JamSetupUtils.CreateSlider(
            panel.transform, "MasterSlider", new Vector2(0.5f, 0.5f),
            new Vector2(110f, -115f), new Vector2(420f, 26f));

        JamSetupUtils.CreateText(
            panel.transform, "BgmLabel", "Music", 26, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
            new Vector2(-160f, -165f), new Vector2(180f, 30f), new Vector2(0.5f, 0.5f));
        bgmSlider = JamSetupUtils.CreateSlider(
            panel.transform, "BgmSlider", new Vector2(0.5f, 0.5f),
            new Vector2(110f, -165f), new Vector2(420f, 26f));

        JamSetupUtils.CreateText(
            panel.transform, "SfxLabel", "SFX", 26, Color.white,
            TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f),
            new Vector2(-160f, -215f), new Vector2(180f, 30f), new Vector2(0.5f, 0.5f));
        sfxSlider = JamSetupUtils.CreateSlider(
            panel.transform, "SfxSlider", new Vector2(0.5f, 0.5f),
            new Vector2(110f, -215f), new Vector2(420f, 26f));

        fullscreenToggle = JamSetupUtils.CreateToggle(
            panel.transform, "FullscreenToggle", "Fullscreen",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -295f));

        JamSetupUtils.CreateText(
            panel.transform, "OptionsHint", "Volumes save automatically in PlayerPrefs",
            20, new Color(1f, 1f, 1f, 0.5f), TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -350f), new Vector2(800f, 30f),
            new Vector2(0.5f, 0.5f));
    }

    private static void BuildGameOverPanel(GameObject panel, GameFlowUI flow)
    {
        JamSetupUtils.CreateText(
            panel.transform, "Title", "GAME OVER", 72, new Color(1f, 0.45f, 0.45f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 220f), new Vector2(900f, 100f), new Vector2(0.5f, 0.5f), true);

        Button retry = JamSetupUtils.CreateButton(
            panel.transform, "RetryButton", "Retry",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(retry.onClick, flow.RestartLevel);

        Button menu = JamSetupUtils.CreateButton(
            panel.transform, "MainMenuButton", "Main Menu",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(menu.onClick, flow.LoadMainMenu);
    }

    private static void BuildVictoryPanel(GameObject panel, GameFlowUI flow)
    {
        JamSetupUtils.CreateText(
            panel.transform, "Title", "VICTORY!", 72, new Color(0.45f, 1f, 0.55f),
            TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 220f), new Vector2(900f, 100f), new Vector2(0.5f, 0.5f), true);

        Button replay = JamSetupUtils.CreateButton(
            panel.transform, "ReplayButton", "Replay",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(replay.onClick, flow.RestartLevel);

        Button menu = JamSetupUtils.CreateButton(
            panel.transform, "MainMenuButton", "Main Menu",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 70f), 30);
        UnityEventTools.AddPersistentListener(menu.onClick, flow.LoadMainMenu);
    }
}
