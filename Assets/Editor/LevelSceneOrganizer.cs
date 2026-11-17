using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time scene tidy-up for any Level_* scene. It groups root objects by
/// responsibility and moves the gameplay-only components off the Canvas so
/// the Hierarchy reads like the level is designed:
///
///   Environment
///     Arena
///       Floor
///       Walls
///     Lighting
///   Gameplay
///     Player
///     Targets
///     Systems
///       StageController
///       LevelBootstrap
///       GoalZone
///   Cameras
///   UI Canvas
///     UI Systems
///     HUD / PausePanel / GameOverPanel / UpgradePanel
///   EventSystem
///
/// Run it from Tools > Organize Level Scene while a level is open.
/// The whole operation is a single Undo step and is safe to run again.
/// </summary>
public static class LevelSceneOrganizer
{
    private const string MenuPath = "Tools/Organize Level Scene";
    private const string UndoLabel = "Organize Level Scene";

    [MenuItem(MenuPath)]
    public static void OrganizeLevelScene()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog(
                "Organize Level Scene",
                "Close Prefab Mode before organizing the level.",
                "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.name.StartsWith("Level_"))
        {
            EditorUtility.DisplayDialog(
                "Organize Level Scene",
                "Open a level scene (Level_00, Level_01, ...) first.\n\n" +
                $"The active scene is '{scene.name}'.",
                "OK");
            return;
        }

        GameObject canvas = FindSceneObject("UI Canvas") ?? FindSceneObject("Canvas");
        GameObject eventSystem = FindSceneObject("EventSystem");

        if (canvas == null)
        {
            Debug.LogError("Organize Level Scene: could not find the Canvas.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoLabel);

        // ------------------------------------------------------------------
        // 1. Groups by responsibility.
        // ------------------------------------------------------------------
        Transform environment = EnsureGroup("Environment", null);
        Transform arena = EnsureGroup("Arena", environment);
        Transform walls = EnsureGroup("Walls", arena);
        Transform lighting = EnsureGroup("Lighting", environment);

        Transform gameplay = EnsureGroup("Gameplay", null);
        Transform targets = EnsureGroup("Targets", gameplay);
        Transform systems = EnsureGroup("Systems", gameplay);

        Transform cameras = EnsureGroup("Cameras", null);

        Transform uiSystems = EnsureGroup("UI Systems", canvas.transform, isUI: true);

        // ------------------------------------------------------------------
        // 2. Static level geometry.
        // ------------------------------------------------------------------
        Reparent(FindSceneObject("Floor"), arena);
        Reparent(FindSceneObject("Wall Top"), walls);
        Reparent(FindSceneObject("Wall Bottom"), walls);
        Reparent(FindSceneObject("Wall Left"), walls);
        Reparent(FindSceneObject("Wall Right"), walls);
        Reparent(FindSceneObject("Global Light 2D"), lighting);
        Reparent(FindSceneObject("Main Camera"), cameras);

        // ------------------------------------------------------------------
        // 3. Gameplay actors. The player is a prefab instance root, so it is
        //    found through its PlayerStats component instead of by name.
        // ------------------------------------------------------------------
        PlayerStats playerStats = Object.FindObjectsByType<PlayerStats>(
            FindObjectsInactive.Include).FirstOrDefault();

        GameObject player = playerStats != null
            ? playerStats.gameObject
            : FindSceneObject("RoguelikePlayer") ?? FindSceneObject("Player");

        if (player != null)
        {
            Undo.RecordObject(player, UndoLabel);
            player.name = "Player";
            Reparent(player, gameplay);
        }
        else
        {
            Debug.LogWarning("Organize Level Scene: no player found to group.");
        }

        TrainingDummy[] dummies = Object.FindObjectsByType<TrainingDummy>(
            FindObjectsInactive.Include);

        foreach (TrainingDummy dummy in dummies.OrderBy(d => d.name))
            Reparent(dummy.gameObject, targets);

        EnemyBase[] enemies = Object.FindObjectsByType<EnemyBase>(
            FindObjectsInactive.Include);

        foreach (EnemyBase enemy in enemies.OrderBy(e => e.name))
            Reparent(enemy.gameObject, targets);

        GoalZone goal = Object.FindObjectsByType<GoalZone>(
            FindObjectsInactive.Include).FirstOrDefault();

        if (goal != null)
            Reparent(goal.gameObject, systems);

        // ------------------------------------------------------------------
        // 4. Split responsibilities inside the Canvas:
        //    gameplay managers move to Gameplay/Systems, UI managers stay
        //    together in UI Canvas/UI Systems.
        // ------------------------------------------------------------------
        // Each responsibility gets its own object; UI stays under the Canvas.
        // Only split these off when the scene still has them on the Canvas.
        GameObject levelBootstrap = canvas.GetComponent<LevelBootstrap>() != null
            ? EnsureChildObject("LevelBootstrap", systems)
            : null;
        GameObject stageController = canvas.GetComponent<StageController>() != null
            ? EnsureChildObject("StageController", systems)
            : null;

        // UI managers first: StageController keeps a reference to
        // StageUpgradeUI, and MoveComponent retargets that reference.
        MoveComponent<SceneUIManager>(canvas, uiSystems.gameObject);
        MoveComponent<StageUpgradeUI>(canvas, uiSystems.gameObject);
        MoveComponent<GameFlowUI>(canvas, uiSystems.gameObject);

        if (levelBootstrap != null)
            MoveComponent<LevelBootstrap>(canvas, levelBootstrap);

        if (stageController != null)
            MoveComponent<StageController>(canvas, stageController);

        // ------------------------------------------------------------------
        // 5. Stable, readable sibling order.
        // ------------------------------------------------------------------
        Undo.RecordObject(canvas, UndoLabel);
        canvas.name = "UI Canvas";

        OrderChildren(null, environment, gameplay, cameras, canvas.transform, eventSystem != null ? eventSystem.transform : null);
        OrderChildren(environment, arena, lighting);
        OrderChildren(arena,
            FindSceneObject("Floor")?.transform,
            walls);
        OrderChildren(walls,
            FindSceneObject("Wall Top")?.transform,
            FindSceneObject("Wall Bottom")?.transform,
            FindSceneObject("Wall Left")?.transform,
            FindSceneObject("Wall Right")?.transform);
        OrderChildren(gameplay,
            player != null ? player.transform : null,
            targets,
            systems);
        OrderChildren(targets,
            dummies.OrderBy(d => d.name).Select(d => d.transform)
                .Concat(enemies.OrderBy(e => e.name).Select(e => e.transform))
                .ToArray());
        OrderChildren(systems,
            levelBootstrap != null ? levelBootstrap.transform : null,
            stageController != null ? stageController.transform : null,
            goal != null ? goal.transform : null);
        OrderChildren(canvas.transform,
            uiSystems,
            FindChild(canvas.transform, "HUD"),
            FindChild(canvas.transform, "PausePanel"),
            FindChild(canvas.transform, "GameOverPanel"),
            FindChild(canvas.transform, "UpgradePanel"));

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = null;
        SceneView.RepaintAll();

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            $"Organize Level Scene: {scene.name} organized into " +
            "Environment / Gameplay / Cameras / UI Canvas. " +
            "Use Ctrl+Z to undo the whole operation.");
    }

    /// <summary>Creates (or reuses) a plain group object.</summary>
    private static Transform EnsureGroup(string name, Transform parent, bool isUI = false)
    {
        Transform existing = FindChild(parent, name);
        if (existing != null)
            return existing;

        GameObject group = isUI
            ? new GameObject(name, typeof(RectTransform))
            : new GameObject(name);

        Undo.RegisterCreatedObjectUndo(group, UndoLabel);
        group.transform.SetParent(parent, false);
        group.transform.localPosition = Vector3.zero;
        group.transform.localRotation = Quaternion.identity;
        group.transform.localScale = Vector3.one;

        if (group.transform is RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        return group.transform;
    }

    /// <summary>Creates (or reuses) a named child object.</summary>
    private static GameObject EnsureChildObject(string name, Transform parent)
    {
        Transform existing = FindChild(parent, name);
        if (existing != null)
            return existing.gameObject;

        GameObject child = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(child, UndoLabel);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = Vector3.zero;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;
        return child;
    }

    private static void Reparent(GameObject child, Transform parent)
    {
        if (child == null || parent == null)
            return;

        if (child.transform.parent == parent)
            return;

        Undo.SetTransformParent(child.transform, parent, true, UndoLabel);
    }

    /// <summary>
    /// Moves a component to another GameObject while preserving its serialized
    /// values, then rewires every scene reference from the old instance.
    /// </summary>
    private static T MoveComponent<T>(GameObject sourceObject, GameObject destinationObject)
        where T : Component
    {
        T destination = destinationObject.GetComponent<T>();
        if (destination != null)
            return destination;

        T source = sourceObject.GetComponent<T>();
        if (source == null)
            return null;

        T copy = Undo.AddComponent<T>(destinationObject);
        Undo.RecordObject(copy, UndoLabel);
        ComponentUtility.CopyComponent(source);
        ComponentUtility.PasteComponentValues(copy);

        RetargetReferences(source, copy);

        Undo.DestroyObjectImmediate(source);
        return copy;
    }

    /// <summary>
    /// Replaces references to one object with another across every component
    /// in the open scene, including UnityEvent persistent-call targets.
    /// </summary>
    private static void RetargetReferences(Object oldReference, Object newReference)
    {
        if (oldReference == null || newReference == null)
            return;

        Component[] components = Object.FindObjectsByType<Component>(
            FindObjectsInactive.Include);

        foreach (Component component in components)
        {
            if (component == null)
                continue;

            SerializedObject serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.GetIterator();
            bool changed = false;

            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                if (property.objectReferenceValue != oldReference)
                    continue;

                property.objectReferenceValue = newReference;
                changed = true;
            }

            if (changed)
                serializedObject.ApplyModifiedProperties();
        }
    }

    private static void OrderChildren(Transform parent, params Transform[] orderedChildren)
    {
        for (int i = 0; i < orderedChildren.Length; i++)
        {
            Transform child = orderedChildren[i];
            if (child == null)
                continue;

            if (child.parent != parent)
                continue;

            if (child.GetSiblingIndex() == i)
                continue;

            Undo.RecordObject(child, UndoLabel);
            child.SetSiblingIndex(i);
        }
    }

    private static Transform FindChild(Transform parent, string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        if (parent == null)
        {
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            return roots
                .Select(root => root.transform)
                .FirstOrDefault(root => root.name == name);
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name)
                return child;
        }

        return null;
    }

    private static GameObject FindSceneObject(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        Transform[] transforms = Object.FindObjectsByType<Transform>(
            FindObjectsInactive.Include);

        Transform match = transforms.FirstOrDefault(transform => transform.name == name);
        return match != null ? match.gameObject : null;
    }
}
