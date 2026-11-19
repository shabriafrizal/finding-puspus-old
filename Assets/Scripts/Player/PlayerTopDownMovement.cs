using UnityEngine;

/// <summary>
/// Top-down 8-directional movement for the roguelike player. The sprite flips
/// left/right toward the mouse cursor while a child aim pivot rotates a full
/// 360 degrees to point at it. Move speed is read from PlayerStats every
/// physics step so upgrades (and the charge penalty) apply immediately.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInputReader))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerTopDownMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer characterSprite;
    [SerializeField] private Transform aimPivot;

    [Header("Facing")]
    [SerializeField] private bool flipSpriteTowardMouse = true;

    private Rigidbody2D body;
    private PlayerInputReader input;
    private PlayerStats stats;
    private Camera mainCamera;
    private float chargeSpeedMultiplier = 1f;
    private Vector2 dashVelocity;
    private float dashTimeRemaining;
    private Vector2 recoilVelocity;
    private float recoilTimeRemaining;
    private float recoilDuration;

    /// <summary>Unit direction from the player toward the mouse cursor.</summary>
    public Vector2 AimDirection { get; private set; } = Vector2.right;

    /// <summary>Body sprite used by the debug color-state placeholder.</summary>
    public SpriteRenderer CharacterSprite => characterSprite;

    /// <summary>True while the dash skill is moving the body.</summary>
    public bool IsDashing => dashTimeRemaining > 0f;

    /// <summary>Unit direction of the active dash, or zero when not dashing.</summary>
    public Vector2 DashDirection =>
        dashVelocity.sqrMagnitude > 0.0001f ? dashVelocity.normalized : Vector2.zero;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        input = GetComponent<PlayerInputReader>();
        stats = GetComponent<PlayerStats>();

        if (characterSprite == null)
            characterSprite = GetComponentInChildren<SpriteRenderer>();

        body.gravityScale = 0f;
        body.freezeRotation = true;

        // Sort the body and the gun by the player's Y so enemies below him draw
        // in front of him. The gun keeps one order above the body.
        SpriteYSorter.Attach(characterSprite, transform, SpriteYSorter.CharacterBaseOrder);

        if (aimPivot != null)
        {
            SpriteRenderer weapon = aimPivot.GetComponentInChildren<SpriteRenderer>();
            if (weapon != null && weapon != characterSprite)
                SpriteYSorter.Attach(weapon, transform, SpriteYSorter.CharacterBaseOrder + 1);
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || stats.IsDead)
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Vector2 screenPosition = input.MouseScreenPosition;
        Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(
            screenPosition.x,
            screenPosition.y,
            -mainCamera.transform.position.z));
        Vector2 mouseWorldPosition = world;

        Vector2 toMouse = mouseWorldPosition - (Vector2)transform.position;
        if (toMouse.sqrMagnitude > 0.0001f)
            AimDirection = toMouse.normalized;

        // Flip the sprite left or right based on the mouse X position.
        if (flipSpriteTowardMouse && characterSprite != null)
        {
            if (mouseWorldPosition.x < transform.position.x)
                characterSprite.flipX = true;  // Looking left.
            else if (mouseWorldPosition.x > transform.position.x)
                characterSprite.flipX = false; // Looking right.
        }

        // Rotate the aim pivot a full 360 degrees toward the mouse.
        if (aimPivot != null)
        {
            Vector2 aimDirection = (mouseWorldPosition - (Vector2)aimPivot.position).normalized;
            float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            aimPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void FixedUpdate()
    {
        // Recoil fades out over its short lifetime even if a dash interrupts it.
        if (recoilTimeRemaining > 0f)
            recoilTimeRemaining = Mathf.Max(0f, recoilTimeRemaining - Time.fixedDeltaTime);

        if (stats.IsDead)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (dashTimeRemaining > 0f)
        {
            dashTimeRemaining -= Time.fixedDeltaTime;
            body.linearVelocity = dashVelocity;
            return;
        }

        float finalSpeed = stats.GetMoveSpeed() * chargeSpeedMultiplier;
        Vector2 velocity = input.Move * finalSpeed;

        // Add the decaying shot recoil on top of normal movement so the player
        // still has control while being pushed backward.
        if (recoilTimeRemaining > 0f && recoilDuration > 0f)
            velocity += recoilVelocity * (recoilTimeRemaining / recoilDuration);

        body.linearVelocity = velocity;
    }

    /// <summary>Called by PlayerChargeShooter while a shot is charging or reloading.</summary>
    public void SetChargeSpeedMultiplier(float multiplier)
    {
        chargeSpeedMultiplier = Mathf.Max(0f, multiplier);
    }

    /// <summary>
    /// Pushes the player a fixed distance in <paramref name="direction"/> over
    /// <paramref name="duration"/> seconds. Used for shot knockback; the push
    /// decays to nothing and combines with normal input movement.
    /// </summary>
    public void ApplyKnockback(Vector2 direction, float distance, float duration)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = -AimDirection;

        duration = Mathf.Max(0.01f, duration);
        recoilVelocity = direction.normalized * (distance / duration);
        recoilTimeRemaining = duration;
        recoilDuration = duration;
    }

    /// <summary>
    /// Dashes in one direction for a fixed distance. Walls still stop the
    /// body because velocity is applied through the Rigidbody2D.
    /// </summary>
    public void Dash(Vector2 direction, float distance, float duration)
    {
        if (direction.sqrMagnitude < 0.01f)
            direction = AimDirection;

        duration = Mathf.Max(0.01f, duration);
        dashVelocity = direction.normalized * (distance / duration);
        dashTimeRemaining = duration;
    }
}
