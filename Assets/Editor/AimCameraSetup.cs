using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Installs the aim-driven camera rig used by the roguelike levels: a
/// CinemachineBrain on the main camera, an <see cref="AimCameraTarget"/> that
/// leads the player toward the cursor, and a CinemachineCamera that follows it.
/// Safe to run repeatedly; existing pieces are reused.
/// </summary>
internal static class AimCameraSetup
{
    private const string TargetName = "Aim Camera Target";
    private const string CinemachineCameraName = "CM Aim Camera";
    private const float FollowDamping = 0.25f;

    [MenuItem("Tools/Roguelike Kit/Install Aim Camera", false, 3)]
    public static void InstallFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Roguelike] Exit Play Mode before installing the aim camera.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogWarning("[Roguelike] Open a saved scene before installing the aim camera.");
            return;
        }

        Transform player = FindPlayer();
        if (player == null)
        {
            Debug.LogWarning("[Roguelike] No PlayerTopDownMovement found in the open scene.");
            return;
        }

        Camera camera = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (camera == null)
        {
            Debug.LogWarning("[Roguelike] No Camera found in the open scene.");
            return;
        }

        int changes = EnsureRig(player, camera);
        if (changes == 0)
        {
            Debug.Log("[Roguelike] Aim camera is already set up.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[Roguelike] Installed aim camera ({changes} change(s)). Save the scene to keep it.");
    }

    /// <summary>
    /// Adds or repairs the rig for <paramref name="player"/>. Returns the number
    /// of objects/components created so callers can report or skip saving.
    /// </summary>
    public static int EnsureRig(Transform player, Camera camera)
    {
        if (player == null || camera == null)
            return 0;

        int changes = 0;

        if (camera.GetComponent<CinemachineBrain>() == null)
        {
            Undo.AddComponent<CinemachineBrain>(camera.gameObject);
            changes++;
        }

        AimCameraTarget target = Object.FindAnyObjectByType<AimCameraTarget>();
        PlayerInputReader input = player.GetComponent<PlayerInputReader>();
        bool createdTarget = target == null;
        if (createdTarget)
        {
            GameObject targetObject = new GameObject(TargetName);
            Undo.RegisterCreatedObjectUndo(targetObject, "Install Aim Camera");
            target = Undo.AddComponent<AimCameraTarget>(targetObject);
            changes++;
        }
        else if (!WiringMatches(target, player, input, camera))
        {
            changes++;
        }

        Undo.RecordObject(target, "Install Aim Camera");
        JamSetupUtils.SetObjectField(target, "player", player);
        JamSetupUtils.SetObjectField(target, "input", input);
        JamSetupUtils.SetObjectField(target, "aimCamera", camera);

        CinemachineCamera cinemachineCamera = FindCinemachineCamera();
        bool createdCamera = cinemachineCamera == null;
        if (createdCamera)
        {
            GameObject cameraObject = new GameObject(CinemachineCameraName);
            Undo.RegisterCreatedObjectUndo(cameraObject, "Install Aim Camera");
            cinemachineCamera = Undo.AddComponent<CinemachineCamera>(cameraObject);
            cinemachineCamera.transform.position =
                new Vector3(player.position.x, player.position.y, player.position.z - 10f);
            changes++;
        }
        else if (cinemachineCamera.Follow != target.transform)
        {
            changes++;
        }

        Undo.RecordObject(cinemachineCamera, "Install Aim Camera");
        cinemachineCamera.Follow = target.transform;

        // Only stamp defaults on a fresh camera so re-running never overwrites
        // lens or priority values the user tuned afterwards.
        if (createdCamera)
        {
            cinemachineCamera.Priority = 10;
            cinemachineCamera.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            cinemachineCamera.Lens.OrthographicSize = camera.orthographicSize;
            cinemachineCamera.Lens.NearClipPlane = camera.nearClipPlane;
            cinemachineCamera.Lens.FarClipPlane = camera.farClipPlane;
        }

        CinemachinePositionComposer composer = cinemachineCamera.GetComponent<CinemachinePositionComposer>();
        if (composer == null)
        {
            composer = Undo.AddComponent<CinemachinePositionComposer>(cinemachineCamera.gameObject);
            composer.CameraDistance = Mathf.Max(0.01f, Mathf.Abs(camera.transform.position.z - player.position.z));
            composer.Damping = new Vector3(FollowDamping, FollowDamping, 0f);
            composer.Composition = new ScreenComposerSettings();
            changes++;
        }

        return changes;
    }

    private static Transform FindPlayer()
    {
        PlayerTopDownMovement movement = Object.FindAnyObjectByType<PlayerTopDownMovement>();
        return movement != null ? movement.transform : null;
    }

    private static bool WiringMatches(
        AimCameraTarget target,
        Transform player,
        PlayerInputReader input,
        Camera camera)
    {
        SerializedObject serialized = new SerializedObject(target);
        return serialized.FindProperty("player").objectReferenceValue == player
            && serialized.FindProperty("input").objectReferenceValue == input
            && serialized.FindProperty("aimCamera").objectReferenceValue == camera;
    }

    private static CinemachineCamera FindCinemachineCamera()
    {
        CinemachineCamera[] cameras = Object.FindObjectsByType<CinemachineCamera>();
        foreach (CinemachineCamera candidate in cameras)
        {
            if (candidate.name == CinemachineCameraName)
                return candidate;
        }

        return null;
    }
}
