using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Extracts the four level UI panels into reusable prefabs and replaces them
/// with prefab instances in Level_00 and Level_01:
///
///   Assets/Prefabs/UI/HUD.prefab
///   Assets/Prefabs/UI/PausePanel.prefab
///   Assets/Prefabs/UI/GameOverPanel.prefab
///   Assets/Prefabs/UI/UpgradePanel.prefab
///
/// Each panel gets its own GameFlowUI component so its buttons never point at a
/// scene object. Editing a prefab then updates both levels. Safe to re-run:
/// existing prefabs are reused, and panels that are already instances are skipped.
///
/// Run from Tools > Roguelike Kit > Extract UI Prefabs.
/// </summary>
public static class LevelUIPrefabSetup
{
    private const string MenuPath = "Tools/Roguelike Kit/Extract UI Prefabs";
    private const string PrefabFolder = "Assets/Prefabs/UI";

    private static readonly string[] LevelScenePaths =
    {
        "Assets/Scenes/Level_00.unity",
        "Assets/Scenes/Level_01.unity"
    };

    private static readonly string[] PanelNames =
    {
        "HUD",
        "PausePanel",
        "GameOverPanel",
        "UpgradePanel"
    };

    [MenuItem(MenuPath)]
    public static void ExtractUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Extract UI Prefabs", "Exit Play Mode first.", "OK");
            return;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog("Extract UI Prefabs", "Close Prefab Mode first.", "OK");
            return;
        }

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string previousScenePath = SceneManager.GetActiveScene().path;
        JamSetupUtils.EnsureFolder(PrefabFolder);

        foreach (string scenePath in LevelScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogWarning($"[UI Prefabs] Missing scene: {scenePath}");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            string result = ProcessScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UI Prefabs] {scene.name}: {result}");
        }

        if (!string.IsNullOrEmpty(previousScenePath) &&
            AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScenePath) != null)
        {
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[UI Prefabs] Done. Edit Assets/Prefabs/UI/*.prefab to update every level.");
    }

    private static string ProcessScene(Scene scene)
    {
        Transform canvas = FindRoot(scene, "Canvas") ?? FindRoot(scene, "UI Canvas");

        if (canvas == null)
        {
            Debug.LogWarning($"[UI Prefabs] {scene.name}: no Canvas found.");
            return "no Canvas";
        }

        int created = 0;
        int skipped = 0;

        foreach (string panelName in PanelNames)
        {
            Transform panel = canvas.Find(panelName);

            if (panel == null)
            {
                Debug.LogWarning($"[UI Prefabs] {scene.name}: '{panelName}' not found under the Canvas.");
                continue;
            }

            if (PrefabUtility.IsPartOfPrefabInstance(panel.gameObject))
            {
                skipped++;
                continue;
            }

            string prefabPath = $"{PrefabFolder}/{panelName}.prefab";
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            if (existingPrefab == null)
            {
                AddLocalGameFlow(panel.gameObject);

                GameObject saved = PrefabUtility.SaveAsPrefabAssetAndConnect(
                    panel.gameObject, prefabPath, InteractionMode.AutomatedAction, out bool success);

                if (!success || saved == null)
                {
                    Debug.LogError($"[UI Prefabs] Failed to create {prefabPath}.");
                    continue;
                }

                created++;
            }
            else
            {
                ReplaceWithPrefab(panel, existingPrefab, panelName);
                created++;
            }
        }

        RepointSceneReferences(canvas);
        return $"created {created}, already instances {skipped}";
    }

    /// <summary>
    /// Buttons inside a panel must target a GameFlowUI that lives inside the
    /// prefab, otherwise the reference is lost when the prefab is saved.
    /// </summary>
    private static void AddLocalGameFlow(GameObject panel)
    {
        bool needsFlow = false;

        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            if (!HasGameFlowCall(button))
                continue;

            needsFlow = true;
            break;
        }

        if (!needsFlow)
            return;

        GameFlowUI flow = panel.GetComponent<GameFlowUI>();

        if (flow == null)
            flow = panel.AddComponent<GameFlowUI>();

        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            RetargetButton(button, flow);
    }

    private static bool HasGameFlowCall(Button button)
    {
        SerializedObject serialized = new SerializedObject(button);
        SerializedProperty calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");

        if (calls == null)
            return false;

        for (int i = 0; i < calls.arraySize; i++)
        {
            SerializedProperty method = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_MethodName");

            if (method != null && !string.IsNullOrEmpty(method.stringValue) &&
                typeof(GameFlowUI).GetMethod(method.stringValue) != null)
            {
                return true;
            }
        }

        return false;
    }

    private static void RetargetButton(Button button, GameFlowUI flow)
    {
        SerializedObject serialized = new SerializedObject(button);
        SerializedProperty calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");

        if (calls == null)
            return;

        bool changed = false;

        for (int i = 0; i < calls.arraySize; i++)
        {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            SerializedProperty method = call.FindPropertyRelative("m_MethodName");
            SerializedProperty target = call.FindPropertyRelative("m_Target");

            if (method == null || target == null || string.IsNullOrEmpty(method.stringValue))
                continue;

            // Only touch calls that belong to GameFlowUI; card buttons and other
            // handlers keep their targets.
            if (typeof(GameFlowUI).GetMethod(method.stringValue) == null)
                continue;

            if (target.objectReferenceValue == flow)
                continue;

            if (target.objectReferenceValue == null || target.objectReferenceValue is GameFlowUI)
            {
                target.objectReferenceValue = flow;
                changed = true;
            }
        }

        if (changed)
            serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ReplaceWithPrefab(Transform panel, GameObject prefab, string panelName)
    {
        Transform parent = panel.parent;
        int siblingIndex = panel.GetSiblingIndex();
        RectTransform sourceRect = panel.GetComponent<RectTransform>();

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = panelName;
        instance.transform.SetSiblingIndex(siblingIndex);

        RectTransform targetRect = instance.GetComponent<RectTransform>();

        if (sourceRect != null && targetRect != null)
        {
            targetRect.anchorMin = sourceRect.anchorMin;
            targetRect.anchorMax = sourceRect.anchorMax;
            targetRect.pivot = sourceRect.pivot;
            targetRect.anchoredPosition3D = sourceRect.anchoredPosition3D;
            targetRect.sizeDelta = sourceRect.sizeDelta;
            targetRect.localRotation = sourceRect.localRotation;
            targetRect.localScale = sourceRect.localScale;
        }

        Object.DestroyImmediate(panel.gameObject);
    }

    /// <summary>Re-points the Canvas-level managers at the prefab instances.</summary>
    private static void RepointSceneReferences(Transform canvas)
    {
        SceneUIManager uiManager = Object.FindAnyObjectByType<SceneUIManager>(FindObjectsInactive.Include);

        if (uiManager != null)
        {
            JamSetupUtils.SetObjectField(uiManager, "hudPanel", FindPanel(canvas, "HUD"));
            JamSetupUtils.SetObjectField(uiManager, "pausePanel", FindPanel(canvas, "PausePanel"));
            JamSetupUtils.SetObjectField(uiManager, "gameOverPanel", FindPanel(canvas, "GameOverPanel"));
        }

        StageUpgradeUI upgradeUI = Object.FindAnyObjectByType<StageUpgradeUI>(FindObjectsInactive.Include);

        if (upgradeUI == null)
            return;

        Transform upgradePanel = canvas.Find("UpgradePanel");
        JamSetupUtils.SetObjectField(upgradeUI, "panelRoot", upgradePanel != null ? upgradePanel.gameObject : null);

        SerializedObject serialized = new SerializedObject(upgradeUI);
        SerializedProperty cards = serialized.FindProperty("cardButtons");

        if (cards == null)
            return;

        cards.arraySize = 3;

        for (int i = 0; i < 3; i++)
        {
            Transform card = upgradePanel != null ? upgradePanel.Find($"Card_{i + 1}") : null;
            UpgradeCardUI cardUI = card != null ? card.GetComponent<UpgradeCardUI>() : null;
            cards.GetArrayElementAtIndex(i).objectReferenceValue = cardUI;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject FindPanel(Transform canvas, string name)
    {
        Transform panel = canvas.Find(name);
        return panel != null ? panel.gameObject : null;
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
