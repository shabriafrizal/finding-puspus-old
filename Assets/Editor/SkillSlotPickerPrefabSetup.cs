using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Turns the equip/keybind menu into authored UI like the HUD:
///
///   Assets/Prefabs/UI/SkillSlotPicker.prefab
///
/// The prefab is built once from the runtime layout, so the script stays the
/// single source of the layout; after that the prefab is what you edit. An
/// inactive prefab instance is placed under every Level_* Canvas and wired to
/// StageUpgradeUI.slotPicker. SkillSlotPickerUI still builds the panel at
/// runtime for scenes that have no instance.
///
/// Run from Tools > Roguelike Kit > Create Skill Slot Picker Prefab.
/// Safe to re-run: an existing prefab and existing instances are reused.
/// </summary>
public static class SkillSlotPickerPrefabSetup
{
    private const string MenuPath = "Tools/Roguelike Kit/Create Skill Slot Picker Prefab";
    private const string PrefabFolder = "Assets/Prefabs/UI";
    private const string PrefabPath = PrefabFolder + "/SkillSlotPicker.prefab";
    private const string ScenesFolder = "Assets/Scenes";
    private const string PanelName = "SkillSlotPicker";

    [MenuItem(MenuPath, false, 6)]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Skill Picker Prefab", "Exit Play Mode first.", "OK");
            return;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog("Skill Picker Prefab", "Close Prefab Mode first.", "OK");
            return;
        }

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        if (prefab == null)
            prefab = BuildPrefab();

        if (prefab == null)
            return;

        string previousScenePath = SceneManager.GetActiveScene().path;
        int placed = 0;

        // Every level gets the instance, so the menu is editable everywhere.
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { ScenesFolder }))
        {
            string scenePath = AssetDatabase.GUIDToAssetPath(guid);

            if (scenePath.IndexOf("/Level_", StringComparison.Ordinal) < 0)
                continue;

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            if (!PlaceInstance(scene, prefab))
                continue;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            placed++;
        }

        if (!string.IsNullOrEmpty(previousScenePath) &&
            AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScenePath) != null)
        {
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Skill Picker] Prefab ready at {PrefabPath}; placed in {placed} level scene(s).");
    }

    /// <summary>Builds the panel from the runtime layout and saves it as a prefab.</summary>
    private static GameObject BuildPrefab()
    {
        JamSetupUtils.EnsureFolder(PrefabFolder);

        Scene workScene = JamSetupUtils.BeginWorkScene(out Scene previousScene, out bool createdTemporaryScene);
        GameObject temp = new GameObject("SkillSlotPickerBuild", typeof(RectTransform));
        GameObject panel = null;

        try
        {
            SkillSlotPickerUI picker = SkillSlotPickerUI.EnsureFor(null, temp.transform);
            panel = picker.gameObject;

            if (panel.transform.parent != temp.transform)
            {
                Debug.LogError("[Skill Picker] A picker already exists in the open scene; close it and re-run.");
                return null;
            }

            panel.name = PanelName;

            // The builder uses a generated runtime sprite; swap it for the
            // builtin UI sprite so the prefab references a real asset.
            Sprite sprite = JamSetupUtils.GetBuiltinUISprite("UISprite");

            foreach (Image image in panel.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite == null || AssetDatabase.Contains(image.sprite))
                    continue;

                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(panel, PrefabPath, out bool success);
            return success ? saved : null;
        }
        finally
        {
            Object.DestroyImmediate(temp);
            JamSetupUtils.EndWorkScene(workScene, previousScene, createdTemporaryScene);
        }
    }

    private static bool PlaceInstance(Scene scene, GameObject prefab)
    {
        Transform canvas = FindRoot(scene, "Canvas") ?? FindRoot(scene, "UI Canvas");

        if (canvas == null)
        {
            Debug.LogWarning($"[Skill Picker] {scene.name}: no Canvas found.");
            return false;
        }

        Transform instance = canvas.Find(PanelName);

        if (instance == null)
        {
            // UpgradePanel already nests an authored picker; reuse it instead of
            // stacking a second modal on the Canvas.
            SkillSlotPickerUI existing = Object.FindAnyObjectByType<SkillSlotPickerUI>(FindObjectsInactive.Include);

            if (existing != null)
            {
                instance = existing.transform;
            }
            else
            {
                GameObject created = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
                created.name = PanelName;
                created.transform.SetAsLastSibling();
                created.SetActive(false);
                instance = created.transform;
            }
        }

        StageUpgradeUI upgradeUI = Object.FindAnyObjectByType<StageUpgradeUI>(FindObjectsInactive.Include);

        if (upgradeUI != null)
            JamSetupUtils.SetObjectField(upgradeUI, "slotPicker", instance.GetComponent<SkillSlotPickerUI>());

        return true;
    }

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name)
                return root.transform;
        }

        return null;
    }
}
