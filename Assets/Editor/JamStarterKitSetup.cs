using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assemblies;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// One-click project setup. Generates:
///  - Assets/Audio/GameMixer.mixer with Master/BGM/SFX groups + exposed volumes
///  - Assets/Resources/[SYSTEMS].prefab with all persistent managers
///  - Assets/Scenes/Level_01.unity, a playable state-loop test level
///  - build settings and MainMenu button wiring
/// </summary>
internal static class JamStarterKitSetup
{
    public const string SystemsPrefabPath = "Assets/Resources/[SYSTEMS].prefab";
    public const string MixerPath = "Assets/Audio/GameMixer.mixer";
    public const string AudioLibraryPath = "Assets/Audio/AudioLibrary.asset";
    public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    public const string LevelScenePath = "Assets/Scenes/Level_01.unity";
    public const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";

    private const string LevelSceneName = "Level_01";
    private const string MainMenuSceneName = "MainMenu";

    public static bool NeedsSetup()
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(SystemsPrefabPath) == null
            || AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) == null
            || AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(AudioLibraryPath) == null
            || AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenePath) == null;
    }

    [MenuItem("Tools/Jam Starter Kit/Setup Project", false, 0)]
    public static void SetupAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Jam] Exit Play Mode before running setup.");
            return;
        }

        JamSetupUtils.EnsureFolder("Assets/Resources");
        JamSetupUtils.EnsureFolder("Assets/Audio");
        JamSetupUtils.EnsureFolder("Assets/Scenes");
        JamSetupUtils.EnsureFolder("Assets/Prefabs/Player");

        AudioMixer mixer = CreateOrLoadMixer();
        AudioLibrarySO audioLibrary = CreateOrLoadAudioLibrary();
        CreateOrLoadSystemsPrefab(mixer, audioLibrary);
        JamDemoSceneBuilder.Build(mixer);
        EnsureBuildSettings();
        WireMainMenu(interactive: false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Jam] Starter kit ready. Open Assets/Resources/[SYSTEMS].prefab to tune the managers, " +
                  "or open Assets/Scenes/MainMenu.unity and press Play.");
    }

    [MenuItem("Tools/Jam Starter Kit/Wire Main Menu Buttons", false, 20)]
    public static void WireMainMenuFromMenu()
    {
        WireMainMenu(interactive: true);
    }

    [MenuItem("Tools/Jam Starter Kit/Select [SYSTEMS] Prefab", false, 40)]
    public static void SelectSystemsPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SystemsPrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("[Jam] [SYSTEMS] prefab does not exist yet. Run Setup Project first.");
            return;
        }

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
    }

    // ------------------------------------------------------------------
    // Audio Mixer
    // ------------------------------------------------------------------

    private static AudioMixer CreateOrLoadMixer()
    {
        AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (existing != null)
        {
            if (MixerLooksComplete(existing))
                return existing;

            // A previous setup run failed halfway. Regenerate the generated mixer.
            AssetDatabase.DeleteAsset(MixerPath);
        }

        bool createdThisRun = false;

        try
        {
            Type controllerType = FindType("UnityEditor.Audio.AudioMixerController");
            Type groupType = FindType("UnityEditor.Audio.AudioMixerGroupController");
            Type exposedType = FindType("UnityEditor.Audio.ExposedAudioParameter");

            if (controllerType == null || groupType == null || exposedType == null)
                throw new InvalidOperationException("AudioMixer editor types were not found.");

            MethodInfo create = controllerType.GetMethod("CreateMixerControllerAtPath",
                BindingFlags.Public | BindingFlags.Static);
            if (create == null)
                throw new InvalidOperationException("CreateMixerControllerAtPath was not found.");

            object controller = create.Invoke(null, new object[] { MixerPath });
            if (controller == null)
                throw new InvalidOperationException("Mixer creation returned null.");

            createdThisRun = true;

            PropertyInfo masterProperty = controllerType.GetProperty("masterGroup",
                BindingFlags.Public | BindingFlags.Instance);
            object master = masterProperty.GetValue(controller);

            MethodInfo createGroup = controllerType.GetMethod("CreateNewGroup",
                new[] { typeof(string), typeof(bool) });
            if (createGroup == null)
                throw new InvalidOperationException("CreateNewGroup was not found.");

            object bgm = createGroup.Invoke(controller, new object[] { "BGM", false });
            object sfx = createGroup.Invoke(controller, new object[] { "SFX", false });

            MethodInfo addChild = controllerType.GetMethod("AddChildToParent",
                new[] { groupType, groupType });
            addChild.Invoke(controller, new[] { bgm, master });
            addChild.Invoke(controller, new[] { sfx, master });

            SetMixerView(controllerType, groupType, controller, master, bgm, sfx);

            // NOTE: AddGroupToCurrentView is intentionally not called. In batch
            // mode the controller has no initialized view array and throws.
            // SetMixerView builds the view directly instead.

            // Expose MasterVol / BGMVol / SFXVol in one assignment.
            var exposedDefinitions = new List<(object Group, string Name)>
            {
                (master, "MasterVol"),
                (bgm, "BGMVol"),
                (sfx, "SFXVol")
            };

            MethodInfo getVolumeGuid = groupType.GetMethod("GetGUIDForVolume", Type.EmptyTypes);
            FieldInfo guidField = exposedType.GetField("guid");
            FieldInfo nameField = exposedType.GetField("name");

            Array exposedArray = Array.CreateInstance(exposedType, exposedDefinitions.Count);
            for (int i = 0; i < exposedDefinitions.Count; i++)
            {
                object entry = Activator.CreateInstance(exposedType);
                guidField.SetValue(entry, getVolumeGuid.Invoke(exposedDefinitions[i].Group, null));
                nameField.SetValue(entry, exposedDefinitions[i].Name);
                exposedArray.SetValue(entry, i);
            }

            controllerType.GetProperty("exposedParameters")
                .SetValue(controller, exposedArray);

            MethodInfo onSubAssetChanged = controllerType.GetMethod("OnSubAssetChanged", Type.EmptyTypes);
            onSubAssetChanged?.Invoke(controller, null);

            EditorUtility.SetDirty((Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);

            Debug.Log("[Jam] Created GameMixer with Master/BGM/SFX groups and exposed volumes.");
        }
        catch (Exception exception)
        {
            // Do not leave a half-built mixer behind, otherwise the next run
            // would load it and silently skip setup.
            if (createdThisRun && AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
                AssetDatabase.DeleteAsset(MixerPath);

            Debug.LogWarning(
                "[Jam] Could not generate the AudioMixer automatically. Volume options will fall back " +
                "to AudioSource volumes. Create an AudioMixer manually with exposed parameters " +
                "'MasterVol', 'BGMVol' and 'SFXVol' if you want mixer routing.\n" + exception);
        }

        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    private static bool MixerLooksComplete(AudioMixer mixer)
    {
        bool hasGroups =
            mixer.FindMatchingGroups("Master/BGM").Length > 0 &&
            mixer.FindMatchingGroups("Master/SFX").Length > 0;

        bool hasParameters =
            mixer.GetFloat("MasterVol", out _) &&
            mixer.GetFloat("BGMVol", out _) &&
            mixer.GetFloat("SFXVol", out _);

        return hasGroups && hasParameters;
    }

    /// <summary>
    /// Populates the mixer's group view. A mixer generated through the
    /// AudioMixerController API starts with an empty view array, which the
    /// Audio Mixer window cannot display (and AddGroupToCurrentView throws on).
    /// </summary>
    private static void SetMixerView(
        Type controllerType,
        Type groupType,
        object controller,
        params object[] groups)
    {
        Type viewType = FindType("UnityEditor.Audio.MixerGroupView");
        if (viewType == null)
            return;

        FieldInfo guidsField = viewType.GetField("guids");
        FieldInfo nameField = viewType.GetField("name");
        PropertyInfo groupIdProperty = groupType.GetProperty("groupID",
            BindingFlags.Public | BindingFlags.Instance);

        if (guidsField == null || nameField == null || groupIdProperty == null)
            return;

        Type guidType = guidsField.FieldType.GetElementType();
        Array guids = Array.CreateInstance(guidType, groups.Length);
        for (int i = 0; i < groups.Length; i++)
            guids.SetValue(groupIdProperty.GetValue(groups[i]), i);

        object view = Activator.CreateInstance(viewType);
        guidsField.SetValue(view, guids);
        nameField.SetValue(view, "View");

        Array views = Array.CreateInstance(viewType, 1);
        views.SetValue(view, 0);

        controllerType.GetProperty("views").SetValue(controller, views);
        controllerType.GetProperty("currentViewIndex").SetValue(controller, 0);
    }

    private static Type FindType(string fullName)
    {
        foreach (Assembly assembly in CurrentAssemblies.GetLoadedAssemblies())
        {
            Type type = assembly.GetType(fullName);
            if (type != null)
                return type;
        }

        return null;
    }

    // ------------------------------------------------------------------
    // Audio library
    // ------------------------------------------------------------------

    private static AudioLibrarySO CreateOrLoadAudioLibrary()
    {
        AudioLibrarySO library = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(AudioLibraryPath);

        if (library == null)
        {
            library = ScriptableObject.CreateInstance<AudioLibrarySO>();
            library.PopulateDefaults();
            AssetDatabase.CreateAsset(library, AudioLibraryPath);
            Debug.Log("[Jam] Created Assets/Audio/AudioLibrary.asset with the template sound entries.");
            return library;
        }

        // Keep the template complete without touching clips the user assigned.
        library.PopulateDefaults();
        EditorUtility.SetDirty(library);
        return library;
    }

    // ------------------------------------------------------------------
    // [SYSTEMS] prefab
    // ------------------------------------------------------------------

    private static GameObject CreateOrLoadSystemsPrefab(AudioMixer mixer, AudioLibrarySO audioLibrary)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(SystemsPrefabPath);
        if (existing != null)
        {
            // Keep the prefab in sync with a mixer that was created later.
            AudioManager existingAudio = existing.GetComponent<AudioManager>();
            OptionsManager existingOptions = existing.GetComponent<OptionsManager>();

            if (existingAudio != null)
            {
                SerializedObject audio = new SerializedObject(existingAudio);
                bool changed = false;

                SerializedProperty mixerProperty = audio.FindProperty("mixer");
                if (mixerProperty != null && mixer != null && mixerProperty.objectReferenceValue != mixer)
                {
                    mixerProperty.objectReferenceValue = mixer;
                    changed = true;
                }

                SerializedProperty libraryProperty = audio.FindProperty("library");
                if (libraryProperty != null && audioLibrary != null &&
                    libraryProperty.objectReferenceValue != audioLibrary)
                {
                    libraryProperty.objectReferenceValue = audioLibrary;
                    changed = true;
                }

                if (changed)
                {
                    audio.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(existingAudio);
                }
            }

            if (existingAudio != null && existingOptions != null)
            {
                SerializedObject options = new SerializedObject(existingOptions);
                SerializedProperty mixerProperty = options.FindProperty("mainMixer");
                if (mixerProperty != null && mixer != null && mixerProperty.objectReferenceValue != mixer)
                {
                    mixerProperty.objectReferenceValue = mixer;
                    options.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(existingOptions);
                }
            }

            return existing;
        }

        Scene previousScene;
        bool createdTemporaryScene;
        Scene workScene = JamSetupUtils.BeginWorkScene(out previousScene, out createdTemporaryScene);

        try
        {
            GameObject root = new GameObject("[SYSTEMS]");
            root.AddComponent<GameManager>();
            SceneLoader sceneLoader = root.AddComponent<SceneLoader>();
            AudioManager audioManager = root.AddComponent<AudioManager>();
            OptionsManager optionsManager = root.AddComponent<OptionsManager>();

            // Fade canvas: its own overlay canvas stays above scene UI and
            // survives scene changes because it is a child of [SYSTEMS].
            GameObject fade = new GameObject("Fade Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(Image));
            fade.transform.SetParent(root.transform, false);

            RectTransform fadeRect = fade.GetComponent<RectTransform>();
            JamSetupUtils.Stretch(fadeRect);

            Canvas fadeCanvas = fade.GetComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 1000;

            CanvasScaler fadeScaler = fade.GetComponent<CanvasScaler>();
            fadeScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            fadeScaler.referenceResolution = new Vector2(1920f, 1080f);

            CanvasGroup fadeGroup = fade.GetComponent<CanvasGroup>();
            fadeGroup.alpha = 1f;
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = true;

            Image fadeImage = fade.GetComponent<Image>();
            fadeImage.color = Color.black;
            fadeImage.raycastTarget = true;

            JamSetupUtils.SetObjectField(sceneLoader, "fadeCanvasGroup", fadeGroup);

            AudioSource bgmSource = root.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;

            AudioSource bgmSourceB = root.AddComponent<AudioSource>();
            bgmSourceB.playOnAwake = false;
            bgmSourceB.loop = true;

            JamSetupUtils.SetObjectField(audioManager, "bgmSource", bgmSource);
            JamSetupUtils.SetObjectField(audioManager, "bgmSourceB", bgmSourceB);
            JamSetupUtils.SetObjectField(audioManager, "library", audioLibrary);
            JamSetupUtils.SetObjectField(audioManager, "mixer", mixer);
            JamSetupUtils.SetObjectField(optionsManager, "mainMixer", mixer);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SystemsPrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Jam] Created Resources/[SYSTEMS].prefab.");
            return prefab;
        }
        finally
        {
            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    // ------------------------------------------------------------------
    // Build settings
    // ------------------------------------------------------------------

    private static void EnsureBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes
            .Where(scene => scene != null && !string.IsNullOrEmpty(scene.path) && File.Exists(scene.path))
            .ToList();

        InsertOrMove(scenes, MainMenuScenePath, 0);
        InsertOrMove(scenes, LevelScenePath, 1);

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void InsertOrMove(List<EditorBuildSettingsScene> scenes, string path, int index)
    {
        EditorBuildSettingsScene existing = scenes.FirstOrDefault(scene => scene.path == path);
        if (existing != null)
            scenes.Remove(existing);
        else
            existing = new EditorBuildSettingsScene(path, true);

        index = Mathf.Clamp(index, 0, scenes.Count);
        scenes.Insert(index, existing);
    }

    // ------------------------------------------------------------------
    // Main menu wiring
    // ------------------------------------------------------------------

    private static void WireMainMenu(bool interactive)
    {
        if (!File.Exists(MainMenuScenePath))
            return;

        Scene scene = SceneManager.GetSceneByPath(MainMenuScenePath);
        bool openedAdditively = false;

        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);
            openedAdditively = true;
        }

        if (scene.isDirty)
        {
            if (!interactive)
            {
                Debug.LogWarning(
                    "[Jam] MainMenu has unsaved changes, so its buttons were not wired automatically. " +
                    "Save the scene, then run Tools > Jam Starter Kit > Wire Main Menu Buttons.");
                if (openedAdditively)
                    EditorSceneManager.CloseScene(scene, true);
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Jam Starter Kit",
                    "MainMenu has unsaved changes. Save it and wire the buttons now?",
                    "Save & Wire",
                    "Cancel"))
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(scene, true);
                return;
            }

            EditorSceneManager.SaveScene(scene);
        }

        Canvas canvas = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            canvas = root.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
                break;
        }

        if (canvas == null)
        {
            Debug.LogWarning("[Jam] MainMenu has no Canvas, so the Start/Quit buttons were not wired.");
            if (openedAdditively)
                EditorSceneManager.CloseScene(scene, true);
            return;
        }

        GameFlowUI flow = canvas.GetComponent<GameFlowUI>();
        if (flow == null)
            flow = canvas.gameObject.AddComponent<GameFlowUI>();

        // A new run starts in the Level_00 training scene, then proceeds to Level_01.
        JamSetupUtils.SetStringField(flow, "firstLevelSceneName", "Level_00");
        JamSetupUtils.SetStringField(flow, "mainMenuSceneName", MainMenuSceneName);

        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);

        Button startButton = FindButton(buttons, "Button Start", "Start", "Start Button");
        Button quitButton = FindButton(buttons, "Button Quit", "Quit", "Quit Button");

        if (startButton != null && startButton.onClick.GetPersistentEventCount() == 0)
            UnityEventTools.AddPersistentListener(startButton.onClick, flow.StartNewGame);

        if (quitButton != null && quitButton.onClick.GetPersistentEventCount() == 0)
            UnityEventTools.AddPersistentListener(quitButton.onClick, flow.QuitGame);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (openedAdditively)
            EditorSceneManager.CloseScene(scene, true);

        Debug.Log("[Jam] MainMenu Start/Quit buttons wired to GameFlowUI.");
    }

    private static Button FindButton(Button[] buttons, params string[] names)
    {
        foreach (Button button in buttons)
        {
            foreach (string name in names)
            {
                if (string.Equals(button.name, name, StringComparison.OrdinalIgnoreCase))
                    return button;
            }
        }

        return null;
    }
}

/// <summary>Runs setup once per editor session if the generated assets are missing.</summary>
[InitializeOnLoad]
internal static class JamAutoSetup
{
    private const string SessionKey = "JamStarterKit.AutoSetupChecked";

    static JamAutoSetup()
    {
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        if (Application.isBatchMode ||
            EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            return;
        }

        if (SessionState.GetBool(SessionKey, false))
            return;

        SessionState.SetBool(SessionKey, true);

        if (JamStarterKitSetup.NeedsSetup())
            JamStarterKitSetup.SetupAll();
    }
}
