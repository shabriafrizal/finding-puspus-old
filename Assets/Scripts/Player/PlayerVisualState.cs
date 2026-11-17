using UnityEngine;

/// <summary>Debug visual states for the player; swap the tint for Animator states later.</summary>
public enum PlayerAnimState
{
    Idle,
    Walk,
    Charge,
    Attack,
    Reload
}

/// <summary>
/// Color placeholder for the player's animation states because there are no
/// clips yet. Priority: Attack (brief shot flash) > Reload > Charge > Walk > Idle.
/// Replace <see cref="Apply"/>'s color write with Animator.Play/CrossFade when
/// sprite animations are added.
/// </summary>
public class PlayerVisualState : MonoBehaviour
{
    [Header("Colors")]
    [SerializeField] private Color walkColor = new Color(0.65f, 0.85f, 1f);
    [SerializeField] private Color chargeColor = new Color(1f, 0.9f, 0.35f);
    [SerializeField] private Color attackColor = new Color(1f, 0.35f, 0.3f);
    [SerializeField] private Color reloadColor = new Color(0.55f, 0.55f, 0.6f);
    [SerializeField] private Color deadColor = new Color(0.25f, 0.25f, 0.3f);

    [Tooltip("How long the shot flash stays red after firing.")]
    [Min(0f)]
    [SerializeField] private float attackFlashDuration = 0.12f;

    private SpriteRenderer body;
    private PlayerInputReader input;
    private PlayerChargeShooter shooter;
    private PlayerStats stats;
    private Color idleColor = Color.white;
    private float attackUntil;

    public PlayerAnimState Current { get; private set; }

    private void Awake()
    {
        input = GetComponent<PlayerInputReader>();
        shooter = GetComponent<PlayerChargeShooter>();
        stats = GetComponent<PlayerStats>();

        PlayerTopDownMovement movement = GetComponent<PlayerTopDownMovement>();
        body = movement != null ? movement.CharacterSprite : null;

        if (body == null)
            body = GetComponentInChildren<SpriteRenderer>();

        if (body != null)
            idleColor = body.color;

        if (shooter != null)
            shooter.OnFired += HandleFired;

        Apply(PlayerAnimState.Idle);
    }

    private void OnDestroy()
    {
        if (shooter != null)
            shooter.OnFired -= HandleFired;
    }

    private void Update()
    {
        if (stats == null || body == null || Time.timeScale == 0f)
            return;

        if (stats.IsDead)
        {
            Apply(PlayerAnimState.Idle, deadColor);
            return;
        }

        if (Time.time < attackUntil)
            Apply(PlayerAnimState.Attack, attackColor);
        else if (shooter != null && shooter.IsReloading)
            Apply(PlayerAnimState.Reload, reloadColor);
        else if (shooter != null && shooter.IsCharging)
            Apply(PlayerAnimState.Charge, chargeColor);
        else if (input != null && input.Move.sqrMagnitude > 0.01f)
            Apply(PlayerAnimState.Walk, walkColor);
        else
            Apply(PlayerAnimState.Idle, idleColor);
    }

    private void HandleFired()
    {
        attackUntil = Time.time + attackFlashDuration;
    }

    private void Apply(PlayerAnimState state, Color? color = null)
    {
        Current = state;
        body.color = color ?? idleColor;
    }
}
