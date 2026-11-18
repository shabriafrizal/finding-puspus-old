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

    [Header("Hit Feedback")]
    [Tooltip("Tint blended in when the player takes a hit.")]
    [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.2f);

    [Tooltip("How long the hit tint takes to fade back to the state color.")]
    [Min(0f)]
    [SerializeField] private float hitFlashDuration = 0.1f;

    [Tooltip("Peak scale of the hit pop. 1 = no pop.")]
    [Min(1f)]
    [SerializeField] private float hitScale = 1.12f;

    [Min(0f)]
    [SerializeField] private float hitScaleDuration = 0.15f;

    private SpriteRenderer body;
    private PlayerInputReader input;
    private PlayerChargeShooter shooter;
    private PlayerStats stats;
    private Color idleColor = Color.white;
    private float attackUntil;
    private float hitFlashUntil;
    private float hitScaleTimeRemaining;
    private Transform scaleTarget;
    private Vector3 baseScale = Vector3.one;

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
        {
            idleColor = body.color;
            scaleTarget = body.transform;
            baseScale = scaleTarget.localScale;
        }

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

        UpdateHitScale();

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

    /// <summary>Red flash and scale pop for one hit. Called by PlayerStats.</summary>
    public void Flash()
    {
        hitFlashUntil = Time.time + hitFlashDuration;
        hitScaleTimeRemaining = hitScaleDuration;

        if (body != null)
            HitParticles.Burst(body.bounds.center, hitColor);
    }

    /// <summary>Pops the sprite out and back to its authored scale over the hit duration.</summary>
    private void UpdateHitScale()
    {
        if (scaleTarget == null || hitScaleTimeRemaining <= 0f)
            return;

        hitScaleTimeRemaining = Mathf.Max(0f, hitScaleTimeRemaining - Time.deltaTime);
        float progress = 1f - hitScaleTimeRemaining / Mathf.Max(0.01f, hitScaleDuration);

        // Sin(0..pi) rises to the peak and lands exactly back on the base scale.
        scaleTarget.localScale = baseScale * (1f + (hitScale - 1f) * Mathf.Sin(progress * Mathf.PI));
    }

    private void Apply(PlayerAnimState state, Color? color = null)
    {
        Current = state;

        if (body == null)
            return;

        Color baseColor = color ?? idleColor;
        float flash = hitFlashDuration > 0f ? (hitFlashUntil - Time.time) / hitFlashDuration : 0f;

        body.color = flash > 0f
            ? Color.Lerp(baseColor, hitColor, Mathf.Clamp01(flash))
            : baseColor;
    }
}
