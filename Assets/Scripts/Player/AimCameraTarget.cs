using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Drives the transform that a Cinemachine camera follows. The target sits on
/// the player and slides a bounded distance toward the mouse cursor, so the
/// camera reveals more of the direction the player is aiming without letting
/// the player drift far off-centre.
///
/// The lead is measured in screen space (how far the cursor is from the centre
/// of the screen), not as a world-space midpoint between the player and the
/// cursor. A world-space midpoint feeds back into itself: as the camera moves
/// toward the cursor, the cursor's world position moves too, so the camera
/// keeps chasing a target it is itself dragging. Screen space is stable.
/// </summary>
[DefaultExecutionOrder(10)]
public class AimCameraTarget : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private Camera aimCamera;

    [Header("Look Ahead")]
    [Tooltip("Fraction of the cursor's distance from screen centre that the camera leads. 0 keeps the player centred.")]
    [SerializeField, Range(0f, 0.75f)] private float lookAheadStrength = 0.35f;

    [Tooltip("Maximum world-space lead, so aiming at a far corner cannot drag the player far off-centre.")]
    [SerializeField, Min(0f)] private float maxLookAhead = 3f;

    [Tooltip("Cursor distance from screen centre, in world units, that is ignored. Stops the camera breathing while aiming near the player.")]
    [SerializeField, Min(0f)] private float deadZoneRadius = 0.5f;

    [Header("Smoothing")]
    [Tooltip("Seconds for the lead to catch up with the cursor. Higher is smoother but laggier.")]
    [SerializeField, Min(0f)] private float smoothingTime = 0.18f;

    [Tooltip("Snap to the player on the first frame instead of sliding in from wherever the target was saved.")]
    [SerializeField] private bool snapOnStart = true;

    private Vector3 currentOffset;
    private Vector3 offsetVelocity;

    /// <summary>Current smoothed lead, in world units, from the player to this target.</summary>
    public Vector2 LookAheadOffset => currentOffset;

    private void Awake()
    {
        if (player == null)
        {
            PlayerTopDownMovement movement = FindAnyObjectByType<PlayerTopDownMovement>();
            if (movement != null)
                player = movement.transform;
        }

        if (input == null && player != null)
            input = player.GetComponent<PlayerInputReader>();

        if (aimCamera == null)
            aimCamera = Camera.main;
    }

    private void Start()
    {
        if (!snapOnStart || player == null)
            return;

        currentOffset = Vector3.zero;
        offsetVelocity = Vector3.zero;
        transform.position = player.position;
    }

    private void Update()
    {
        if (player == null)
            return;

        if (aimCamera == null)
            aimCamera = Camera.main;

        // Pause menus freeze the camera exactly where it is.
        if (Time.timeScale == 0f)
            return;

        Vector2 targetOffset = ComputeLookAhead();
        currentOffset = smoothingTime > 0f
            ? Vector3.SmoothDamp(currentOffset, targetOffset, ref offsetVelocity, smoothingTime)
            : (Vector3)targetOffset;

        Vector3 position = player.position + currentOffset;
        position.z = player.position.z;
        transform.position = position;
    }

    private Vector2 ComputeLookAhead()
    {
        if (aimCamera == null || !aimCamera.orthographic)
            return Vector2.zero;

        Vector2 screenPosition;
        if (input != null)
            screenPosition = input.MouseScreenPosition;
        else if (Mouse.current != null)
            screenPosition = Mouse.current.position.ReadValue();
        else
            return Vector2.zero;

        float worldPerPixel = (2f * aimCamera.orthographicSize) / Mathf.Max(1, Screen.height);
        Vector2 screenCentre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 cursorFromCentre = (screenPosition - screenCentre) * worldPerPixel;

        float distance = cursorFromCentre.magnitude;
        if (distance <= deadZoneRadius || distance <= 0.0001f)
            return Vector2.zero;

        // Start the lead from zero at the edge of the dead zone instead of
        // jumping as soon as the cursor leaves it.
        float lead = Mathf.Min((distance - deadZoneRadius) * lookAheadStrength, maxLookAhead);
        return cursorFromCentre / distance * lead;
    }

    private void OnDrawGizmosSelected()
    {
        if (player == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(player.position + currentOffset, 0.15f);
        Gizmos.DrawLine(player.position, player.position + currentOffset);
    }
}
