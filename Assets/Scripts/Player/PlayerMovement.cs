using UnityEngine;

/// <summary>
/// Simple 2D platformer movement for the jam player prefab. Horizontal motion
/// uses acceleration, jumping has coyote time and input buffering.
/// Replace or extend once your core toy proves fun.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float acceleration = 70f;
    [SerializeField] private float jumpForce = 12f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.16f;
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Visuals")]
    [SerializeField] private bool flipSprite = true;

    private Rigidbody2D body;
    private PlayerInputReader input;
    private Collider2D ownCollider;
    private SpriteRenderer spriteRenderer;
    private float coyoteTimer;
    private float jumpBufferTimer;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        input = GetComponent<PlayerInputReader>();
        ownCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        jumpBufferTimer = input.JumpPressed
            ? jumpBufferTime
            : jumpBufferTimer - Time.deltaTime;

        coyoteTimer = IsGrounded()
            ? coyoteTime
            : coyoteTimer - Time.deltaTime;

        if (flipSprite && spriteRenderer != null && Mathf.Abs(input.Move.x) > 0.01f)
            spriteRenderer.flipX = input.Move.x < 0f;
    }

    private void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;
        float targetX = input.Move.x * moveSpeed;
        float nextX = Mathf.MoveTowards(velocity.x, targetX, acceleration * Time.fixedDeltaTime);

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            body.linearVelocity = new Vector2(nextX, jumpForce);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            return;
        }

        body.linearVelocity = new Vector2(nextX, velocity.y);
    }

    private bool IsGrounded()
    {
        Vector2 point = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + Vector2.down * 0.55f;

        Collider2D[] hits = Physics2D.OverlapCircleAll(point, groundCheckRadius, groundLayer);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit == ownCollider)
                continue;

            // Ignore our own child colliders too.
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
