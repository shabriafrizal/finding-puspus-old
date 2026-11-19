using UnityEngine;

/// <summary>Player animation states, highest priority first: Attack, Reload, Charge, Walk, Idle.</summary>
public enum PlayerAnimState
{
    Idle,
    Walk,
    Charge,
    Attack,
    Reload
}

/// <summary>
/// Drives the player's sprite flipbook: Idle / Walk / Charge / Attack / Reload
/// each play their own clip (charge uses the aim/strain poses, separate from the
/// reload poses), and death freezes on the idle clip tinted dark. Attack plays
/// once per shot and holds its last frame; the rest loop. With no clips assigned
/// the component keeps the old color-tint placeholder, so unsculpted prefabs
/// still work.
/// </summary>
public class PlayerVisualState : MonoBehaviour
{
    [Header("Sprite Clips (optional)")]
    [Tooltip("Loops while the player stands still (also used for death).")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;

    [Tooltip("Loops while the attack button is held. Falls back to idle/walk when empty.")]
    [SerializeField] private Sprite[] chargeFrames;

    [Tooltip("Plays once per shot and holds the last frame until the shot state ends.")]
    [SerializeField] private Sprite[] attackFrames;

    [Tooltip("Loops for the whole reload, like the charge loop.")]
    [SerializeField] private Sprite[] reloadFrames;

    [Header("Playback")]
    [Min(1f)]
    [SerializeField] private float framesPerSecond = 10f;

    [Tooltip("Slower rate for the held-charge effort loop.")]
    [Min(1f)]
    [SerializeField] private float chargeFramesPerSecond = 5f;

    [Tooltip("Slower rate so the reload reads as one deliberate cycle.")]
    [Min(1f)]
    [SerializeField] private float reloadFramesPerSecond = 5f;

    [Header("Colors")]
    [Tooltip("Fallback tints used only when the matching clip is empty.")]
    [SerializeField] private Color walkColor = new Color(0.65f, 0.85f, 1f);
    [SerializeField] private Color chargeColor = new Color(1f, 0.9f, 0.35f);
    [SerializeField] private Color attackColor = new Color(1f, 0.35f, 0.3f);
    [SerializeField] private Color reloadColor = new Color(0.55f, 0.55f, 0.6f);
    [SerializeField] private Color deadColor = new Color(0.25f, 0.25f, 0.3f);

    [Tooltip("How long the shot flash stays red after firing when no attack clip is assigned.")]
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

    [Header("Squash & Stretch")]
    [Tooltip("Walk bounce: squashes vertically on each step. 0 = off.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float walkSquash = 0.08f;

    [Min(0f)]
    [SerializeField] private float walkSquashFrequency = 8f;

    [Tooltip("Gentle idle breathing. 0 = off.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float idleBreath = 0.02f;

    [Min(0f)]
    [SerializeField] private float idleBreathFrequency = 1.5f;

    [Tooltip("Stretch along the dash direction, squeezed on the other axis. 0 = off.")]
    [Range(0f, 1f)]
    [SerializeField] private float dashStretch = 0.35f;

    [Tooltip("Seconds between dust puffs while dashing.")]
    [Min(0.01f)]
    [SerializeField] private float dashDustInterval = 0.06f;

    private SpriteRenderer body;
    private PlayerInputReader input;
    private PlayerChargeShooter shooter;
    private PlayerStats stats;
    private PlayerTopDownMovement movement;
    private Color idleColor = Color.white;
    private float attackUntil;
    private float hitFlashUntil;
    private float hitScaleTimeRemaining;
    private Transform scaleTarget;
    private Vector3 baseScale = Vector3.one;
    private Sprite[] clip;
    private float frameDuration = 0.1f;
    private float frameTimer;
    private int frameIndex;
    private bool oneShot;
    private bool wasDashing;
    private float nextDashDustTime;

    public PlayerAnimState Current { get; private set; }

    /// <summary>True once any clip has frames. Without clips the tint placeholder is used.</summary>
    public bool HasClips =>
        (idleFrames != null && idleFrames.Length > 0) ||
        (walkFrames != null && walkFrames.Length > 0) ||
        (chargeFrames != null && chargeFrames.Length > 0) ||
        (attackFrames != null && attackFrames.Length > 0) ||
        (reloadFrames != null && reloadFrames.Length > 0);

    private void Awake()
    {
        input = GetComponent<PlayerInputReader>();
        shooter = GetComponent<PlayerChargeShooter>();
        stats = GetComponent<PlayerStats>();

        movement = GetComponent<PlayerTopDownMovement>();
        body = movement != null ? movement.CharacterSprite : null;

        if (body == null)
            body = GetComponentInChildren<SpriteRenderer>();

        if (body != null)
        {
            // Clip art is drawn with its own colors; the tint only stays for hit/death.
            idleColor = HasClips ? Color.white : body.color;
            if (HasClips)
                body.color = Color.white;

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

        UpdateScale(Time.deltaTime);
        UpdateDashDust();

        if (stats.IsDead)
        {
            Apply(PlayerAnimState.Idle);
            body.color = Tint(deadColor);
            return;
        }

        AdvanceFrames(Time.deltaTime);

        if (Time.time < attackUntil)
            Apply(PlayerAnimState.Attack);
        else if (shooter != null && shooter.IsReloading)
            Apply(PlayerAnimState.Reload);
        else if (shooter != null && shooter.IsCharging)
            Apply(PlayerAnimState.Charge);
        else if (IsMoving)
            Apply(PlayerAnimState.Walk);
        else
            Apply(PlayerAnimState.Idle);
    }

    private void HandleFired()
    {
        attackUntil = Time.time + AttackDuration;

        // Restart on every shot; Update's repeated Apply would otherwise keep
        // the clip that already finished.
        if (HasClips)
            SetClip(attackFrames, true);
    }

    /// <summary>Red flash and scale pop for one hit. Called by PlayerStats.</summary>
    public void Flash()
    {
        hitFlashUntil = Time.time + hitFlashDuration;
        hitScaleTimeRemaining = hitScaleDuration;

        if (body != null)
            HitParticles.Burst(body.bounds.center, hitColor);
    }

    /// <summary>
    /// Writes one scale per frame: the hit pop, the walk/idle squash and the
    /// dash stretch all compose here so they cannot fight over localScale.
    /// </summary>
    private void UpdateScale(float deltaTime)
    {
        if (scaleTarget == null)
            return;

        float pop = 1f;

        if (hitScaleTimeRemaining > 0f)
        {
            hitScaleTimeRemaining = Mathf.Max(0f, hitScaleTimeRemaining - deltaTime);
            float progress = 1f - hitScaleTimeRemaining / Mathf.Max(0.01f, hitScaleDuration);

            // Sin(0..pi) rises to the peak and lands exactly back on the base scale.
            pop = 1f + (hitScale - 1f) * Mathf.Sin(progress * Mathf.PI);
        }

        Vector2 squash = Vector2.one;

        if (stats != null && !stats.IsDead)
        {
            if (movement != null && movement.IsDashing)
            {
                // Stretch along the dash axes; the other axis squeezes to keep the size.
                Vector2 direction = movement.DashDirection;
                float x = Mathf.Abs(direction.x);
                float y = Mathf.Abs(direction.y);
                squash.x = 1f + dashStretch * (x - 0.5f * y);
                squash.y = 1f + dashStretch * (y - 0.5f * x);
            }
            else if (Current == PlayerAnimState.Walk)
            {
                float bounce = Mathf.Sin(Time.time * walkSquashFrequency * Mathf.PI * 2f);
                squash.x *= 1f - walkSquash * 0.5f * bounce;
                squash.y *= 1f + walkSquash * bounce;
            }
            else if (Current == PlayerAnimState.Idle)
            {
                float breath = Mathf.Sin(Time.time * idleBreathFrequency * Mathf.PI * 2f);
                squash.x *= 1f - idleBreath * 0.5f * breath;
                squash.y *= 1f + idleBreath * breath;
            }
        }

        scaleTarget.localScale = new Vector3(
            baseScale.x * squash.x * pop,
            baseScale.y * squash.y * pop,
            baseScale.z * pop);
    }

    /// <summary>Puffs dust off the feet at dash start and a few times while it lasts.</summary>
    private void UpdateDashDust()
    {
        if (movement == null || body == null || (stats != null && stats.IsDead) ||
            !movement.IsDashing)
        {
            wasDashing = false;
            return;
        }

        if (wasDashing && Time.time < nextDashDustTime)
            return;

        wasDashing = true;
        nextDashDustTime = Time.time + dashDustInterval;

        Bounds bounds = body.bounds;
        HitParticles.DashDust(
            new Vector3(bounds.center.x, bounds.min.y + 0.03f, bounds.center.z),
            movement.DashDirection);
    }

    private void Apply(PlayerAnimState state)
    {
        Current = state;

        if (body == null)
            return;

        if (!HasClips)
        {
            body.color = Tint(ColorFor(state));
            return;
        }

        SetClip(ClipFor(state));
        body.color = Tint(Color.white);
    }

    private Sprite[] ClipFor(PlayerAnimState state)
    {
        switch (state)
        {
            case PlayerAnimState.Walk:
                return walkFrames;
            case PlayerAnimState.Attack:
                return attackFrames;
            case PlayerAnimState.Reload:
                return reloadFrames != null && reloadFrames.Length > 0
                    ? reloadFrames
                    : LocomotionClip;
            case PlayerAnimState.Charge:
                return chargeFrames != null && chargeFrames.Length > 0
                    ? chargeFrames
                    : LocomotionClip;
            default:
                return idleFrames;
        }
    }

    private Sprite[] LocomotionClip =>
        IsMoving ? walkFrames : idleFrames;

    private bool IsMoving =>
        input != null && input.Move.sqrMagnitude > 0.01f;

    private Color ColorFor(PlayerAnimState state)
    {
        switch (state)
        {
            case PlayerAnimState.Walk:
                return walkColor;
            case PlayerAnimState.Charge:
                return chargeColor;
            case PlayerAnimState.Attack:
                return attackColor;
            case PlayerAnimState.Reload:
                return reloadColor;
            default:
                return idleColor;
        }
    }

    private float AttackDuration
    {
        get
        {
            if (!HasClips || attackFrames == null)
                return attackFlashDuration;

            return Mathf.Max(attackFlashDuration, attackFrames.Length / Mathf.Max(1f, framesPerSecond));
        }
    }

    private void SetClip(Sprite[] frames, bool restart = false)
    {
        if (body == null || frames == null || frames.Length == 0 || (!restart && frames == clip))
            return;

        clip = frames;
        frameIndex = 0;
        frameTimer = 0f;
        frameDuration = 1f / Mathf.Max(1f, FrameRateFor(frames));
        oneShot = frames == attackFrames;
        body.sprite = clip[0];
    }

    /// <summary>Charge and reload run slower than the locomotion/attack clips.</summary>
    private float FrameRateFor(Sprite[] frames)
    {
        if (frames != null && frames == chargeFrames)
            return chargeFramesPerSecond;

        if (frames != null && frames == reloadFrames)
            return reloadFramesPerSecond;

        return framesPerSecond;
    }

    private void AdvanceFrames(float deltaTime)
    {
        if (clip == null || clip.Length <= 1)
            return;

        frameTimer += deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;

            if (frameIndex >= clip.Length)
            {
                if (oneShot)
                {
                    frameIndex = clip.Length - 1;
                    frameTimer = 0f;
                    break;
                }

                frameIndex = 0;
            }

            body.sprite = clip[frameIndex];
        }
    }

    private Color Tint(Color baseColor)
    {
        float flash = hitFlashDuration > 0f ? (hitFlashUntil - Time.time) / hitFlashDuration : 0f;

        return flash > 0f
            ? Color.Lerp(baseColor, hitColor, Mathf.Clamp01(flash))
            : baseColor;
    }
}
