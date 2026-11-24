using System;
using System.Collections;
using UnityEngine;

/// <summary>Finite-state machine states shared by every enemy archetype.</summary>
public enum EnemyState
{
    /// <summary>Unaware. The enemy wanders inside its roam radius and watches for the player.</summary>
    Idle,

    /// <summary>Spotted the player. Stops, turns to face them and shows the "!" once, then attacks.</summary>
    Standby,

    /// <summary>Aware. Chases the player and attacks whenever they are in range.</summary>
    Attack,

    /// <summary>Health reached zero. Used by the alert UI to clear immediately.</summary>
    Dead
}

/// <summary>
/// Visual states fed to <see cref="EnemySpriteAnimator"/> (or to the color-tint
/// fallback when an archetype has no art).
/// </summary>
public enum EnemyVisualState
{
    Idle,
    Walk,
    Attack,
    Die
}

/// <summary>
/// Shared enemy brain: target acquisition, a strict three-state machine
/// (Idle → Standby → Attack), alert propagation, knockback and damage/death
/// handling. Movement is 2D physics based (the project is a 2D top-down game):
/// the base writes a desired velocity that <see cref="FixedUpdate"/> applies to
/// the attached <see cref="Rigidbody2D"/>, so walls and other colliders block the
/// enemy instead of being walked through.
///
/// The state machine is edge-triggered on purpose: <see cref="StateChanged"/> and
/// the "!" indicator fire only when a state really changes, and
/// <see cref="EnemyState.Attack"/> covers both chasing and striking. That means
/// walking in and out of attack range can never re-trigger the alert icon.
///
/// Concrete archetypes implement <see cref="PerformAttack"/> and may override
/// <see cref="UpdateIdle"/>, <see cref="UpdateStandby"/> or
/// <see cref="UpdateAttack"/>. The base class deliberately owns the state
/// transitions so alert propagation and death handling cannot be bypassed.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public abstract class EnemyBase : MonoBehaviour, IDamageable, IDamageableWithInfo
{
    /// <summary>Raised only when the state actually changes. The alert UI listens to this.</summary>
    public event Action<EnemyState> StateChanged;

    /// <summary>Raised after every hit: (enemy, currentHealth, maxHealth).</summary>
    public event Action<EnemyBase, float, float> HealthChanged;

    /// <summary>Raised once when the enemy dies, before the object is destroyed.</summary>
    public event Action<EnemyBase> Died;

    [Header("Configuration")]
    [SerializeField] private EnemyStatsSO stats;

    [Tooltip("Optional explicit player. When empty the enemy finds PlayerStats at runtime.")]
    [SerializeField] private Transform playerTarget;

    [Header("Layers")]
    [Tooltip("Used by the alert broadcast query. Leave empty to scan all layers; results are filtered by component.")]
    [SerializeField] private LayerMask enemyLayerMask;

    [Tooltip("Walls and other sight blockers. Used for line of sight and steering avoidance. Leave empty to disable both.")]
    [SerializeField] private LayerMask obstacleLayerMask;

    [Header("Steering")]
    [Tooltip("Optional visual child rotated toward the target. Auto-finds the first SpriteRenderer when empty.")]
    [SerializeField] private Transform visualRoot;

    [Tooltip("How far ahead the enemy looks for walls while chasing.")]
    [Min(0.1f)]
    [SerializeField] private float avoidanceLookAhead = 1.2f;

    [Tooltip("How strongly the enemy slides along a wall it is about to hit.")]
    [Range(0f, 2f)]
    [SerializeField] private float avoidanceStrength = 1f;

    [Tooltip("Off keeps the sprite upright and flips it left/right. On rotates the visual root toward the target.")]
    [SerializeField] private bool rotateVisual;

    [Header("Physics Movement")]
    [Tooltip("Acceleration used to reach the steering velocity (units/s²). Higher is snappier; " +
             "lower lets hits and collisions carry the enemy further before it regains control.")]
    [Min(0f)]
    [SerializeField] private float moveAcceleration = 60f;

    [Tooltip("Acceleration used to brake when there is no steering target (units/s²). " +
             "Higher stops the enemy more crisply after a state change or a miss.")]
    [Min(0f)]
    [SerializeField] private float stopAcceleration = 90f;

    [Header("Standby (Alert Reaction)")]
    [Tooltip("Fallback seconds the Standby state waits for the ! indicator. EnemyAlertUI " +
             "overrides this with its real pop duration, so the transition always waits for " +
             "the animation; this value only matters when no alert UI exists.")]
    [Min(0f)]
    [SerializeField] private float alertIndicatorDuration = 0.3f;

    [Tooltip("Extra beat after the ! has appeared before the chase starts. Gives the player time to react.")]
    [Min(0f)]
    [SerializeField] private float standbyHoldDuration = 0.15f;

    [Tooltip("Turn rate toward the player while standing by, in degrees per second. 0 snaps instantly.")]
    [Min(0f)]
    [SerializeField] private float standbyTurnSpeed = 720f;

    [Header("Aggro")]
    [Tooltip("Extra distance added to the chase leash whenever this enemy is damaged (or " +
             "alerted by a neighbour). A hit from outside detection range then still commits " +
             "the enemy instead of dropping the chase on the next frame.")]
    [Min(0f)]
    [SerializeField] private float aggroLeashBuffer = 4f;

    [Header("Knockback")]
    [Tooltip("Scales every push this enemy receives. 1 = use the incoming distance as-is.")]
    [Min(0f)]
    [SerializeField] private float knockbackScale = 1f;

    [Header("Feedback")]
    [Tooltip("Creates a floating EnemyHealthBarUI above this enemy if one is not already present.")]
    [SerializeField] private bool showHealthBar = true;
    [SerializeField] private bool showDamageText = true;
    [SerializeField] private Vector3 damageTextOffset = new Vector3(0f, 0.6f, 0f);
    [SerializeField] private float deathDestroyDelay = 0.35f;

    /// <summary>Library sound names for hit, death and attack. Null is silent; each archetype overrides its own.</summary>
    protected virtual string HitSound => null;
    protected virtual string DeathSound => null;
    protected virtual string AttackSound => null;

    [Header("Hit Feedback")]
    [Tooltip("Tint blended in when the enemy takes a hit. Invisible when the color-placeholder tinting is off.")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.25f, 0.2f);

    [Tooltip("How long the hit tint takes to fade back to the state color.")]
    [Min(0f)]
    [SerializeField] private float hitFlashDuration = 0.1f;

    [Tooltip("Peak scale of the hit pop on the visual. 1 = no pop.")]
    [Min(1f)]
    [SerializeField] private float hitScale = 1.2f;

    [Min(0f)]
    [SerializeField] private float hitScaleDuration = 0.15f;

    [Header("Squash & Stretch")]
    [Tooltip("Walk bounce: squashes vertically on each step. 0 = off.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float walkSquash = 0.08f;

    [Min(0f)]
    [SerializeField] private float walkSquashFrequency = 6f;

    [Tooltip("Gentle idle breathing. 0 = off.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float idleBreath = 0.02f;

    [Min(0f)]
    [SerializeField] private float idleBreathFrequency = 1.2f;

    [Tooltip("Stretch toward the player during the attack wind-up. 0 = off.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float attackStretch = 0.15f;

    [Min(0f)]
    [SerializeField] private float attackStretchDuration = 0.2f;

    [Header("Attack Timing")]
    [Tooltip("Seconds between the attack decision and PerformAttack. Set 0 when an Animation Event lands the hit.")]
    [Min(0f)]
    [SerializeField] private float attackWindUp = 0.25f;

    [Tooltip("Melee only: when on, PerformAttack does not deal damage; call AnimationDealDamage() from the attack clip's event.")]
    [SerializeField] private bool hitOnAnimationEvent;

    [Header("Debug Visual (color placeholders)")]
    [SerializeField] private bool tintStateColors = true;
    [SerializeField] private Color walkColor = new Color(0.65f, 0.85f, 1f);
    [SerializeField] private Color attackColor = new Color(1f, 0.35f, 0.3f);
    [SerializeField] private Color dieColor = new Color(0.25f, 0.25f, 0.3f);

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    private const float TargetScanInterval = 0.5f;
    private const int AlertBufferSize = 32;
    private const float RoamArriveDistance = 0.3f;
    private const float MaxKnockbackSpeed = 40f;

    // Vertical-ish aim: below this |x| the sprite keeps its last facing. Without
    // it, physics jitter around x = 0 flips the sprite every frame.
    private const float FacingFlipDeadzone = 0.15f;

    // Player hit knockback: a 20-damage hit shoves ~4.8 units (2x the old 0.12).
    private const float KnockbackPerDamage = 0.24f;
    private const float HitKnockbackDuration = 0.15f;

    private readonly Collider2D[] alertHits = new Collider2D[AlertBufferSize];

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private SpriteRenderer visualRenderer;
    private EnemySpriteAnimator visualAnimator;
    private Color idleColor = Color.white;
    private Vector3 visualBaseScale = Vector3.one;
    private float hitFlashTimeRemaining;
    private float hitScaleTimeRemaining;
    private float attackStretchTimeRemaining;
    private Transform target;
    private IDamageable targetDamageable;
    private Vector2 desiredVelocity;
    private float nextAttackTime;
    private float nextTargetScanTime;
    private bool isDead;
    private bool isAttacking;
    private Coroutine attackRoutine;

    // Roaming.
    private Vector2 homePosition;
    private Vector2 roamDestination;
    private float roamWaitUntil;
    private float roamDeadline;
    private bool hasRoamDestination;

    // Standby.
    private float standbyWaitRemaining;
    private float standbyHoldRemaining;
    private bool indicatorReported;

    // Aggro.
    private float chaseLeashOverride;

    // Knockback.
    private float knockbackTimeRemaining;

    // Wall-slide side. Remembered so a head-on approach (dot ≈ 0) cannot flip
    // the avoidance tangent every frame and make the enemy shake left/right.
    private float avoidanceSide = 1f;

    /// <summary>Tuning asset assigned in the Inspector.</summary>
    public EnemyStatsSO Stats => stats;

    /// <summary>Runtime spawners inject tuning here while the object is still inactive.</summary>
    public void SetStatsForRuntime(EnemyStatsSO runtimeStats)
    {
        stats = runtimeStats;
    }

    /// <summary>Runtime spawners can restyle the placeholder tint per visual state.</summary>
    protected void SetStateColors(Color walk, Color attack, Color die)
    {
        walkColor = walk;
        attackColor = attack;
        dieColor = die;
    }

    /// <summary>Current state of the finite state machine.</summary>
    public EnemyState State { get; private set; } = EnemyState.Idle;

    /// <summary>True once health reached zero. Attacks, alerts and movement ignore dead enemies.</summary>
    public bool IsDead => isDead;

    /// <summary>Visual state; drives the sprite flipbook when one is assigned, otherwise the debug tint.</summary>
    public EnemyVisualState VisualState { get; private set; } = EnemyVisualState.Idle;

    /// <summary>True while the shared attack wind-up is running (movement is locked).</summary>
    protected bool IsAttacking => isAttacking;

    /// <summary>Melee archetypes skip their automatic hit and wait for an Animation Event.</summary>
    protected bool HitOnAnimationEvent => hitOnAnimationEvent;

    /// <summary>Seconds the shared wind-up waits before PerformAttack.</summary>
    protected virtual float AttackWindUp => attackWindUp;

    /// <summary>IDamageable contract. Player projectiles check this before applying damage.</summary>
    public bool IsAlive => !isDead;

    /// <summary>True while the enemy is staggered by an incoming hit and coasting on its momentum.</summary>
    public bool IsKnockedBack => knockbackTimeRemaining > 0f;

    /// <summary>World position the enemy roams around (captured on spawn).</summary>
    public Vector2 HomePosition => homePosition;

    public float CurrentHealth { get; private set; }

    public float MaxHealth => stats != null ? stats.MaxHealth : 0f;

    /// <summary>Resolved player transform, or null while searching.</summary>
    public Transform Target => target;

    /// <summary>Rigidbody2D cached in Awake; exposed for archetype-specific movement.</summary>
    public Rigidbody2D Body => body;

    /// <summary>The damageable component on the current target, cached to avoid per-frame GetComponent calls.</summary>
    protected IDamageable TargetDamageable => targetDamageable;

    protected bool HasTarget => target != null;

    /// <summary>True when the attack cooldown has elapsed. Ranged enemies gate firing on this too.</summary>
    protected bool IsAttackReady => Time.time >= nextAttackTime;

    /// <summary>Distance to the target, or infinity when there is no target.</summary>
    protected float DistanceToTarget =>
        target != null ? Vector2.Distance(transform.position, target.position) : float.PositiveInfinity;

    /// <summary>
    /// Current chase give-up distance. Starts at <see cref="EnemyStatsSO.DeaggroRadius"/>
    /// and is pinned past the hit distance when the enemy is damaged or alerted, so it can
    /// never lose interest on the same frame it woke up.
    /// </summary>
    protected float CurrentDeaggroRadius =>
        stats != null ? Mathf.Max(stats.DeaggroRadius, chaseLeashOverride) : 0f;

    protected virtual void Awake()
    {
        homePosition = transform.position;

        body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            // Top-down 2D: no gravity, no physics spin, smooth interpolation.
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.linearDamping = 0f;
            body.angularVelocity = 0f;

            if (body.bodyType == RigidbodyType2D.Dynamic)
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        bodyCollider = GetComponent<Collider2D>();
        if (bodyCollider == null)
        {
            // The alert broadcast and damage-text anchoring both need a collider.
            // Add one so a hand-built prefab still works instead of silently
            // failing to alert neighbours.
            bodyCollider = gameObject.AddComponent<CircleCollider2D>();
            Debug.LogWarning($"{name}: EnemyBase had no Collider2D; added a CircleCollider2D at runtime.", this);
        }

        ResolveVisualRoot();

        // Search children too: the boss keeps its animator on the visual child.
        visualAnimator = GetComponentInChildren<EnemySpriteAnimator>();

        if (visualRenderer != null)
        {
            idleColor = visualRenderer.color;
            visualBaseScale = visualRenderer.transform.localScale;

            // Player and enemies share one order band so their sprites overlap
            // by Y instead of the player always winning at a fixed order.
            SpriteYSorter.Attach(visualRenderer, transform, SpriteYSorter.CharacterBaseOrder);
        }

        SetVisualState(EnemyVisualState.Idle);

        if (stats == null)
        {
            Debug.LogError($"{name}: assign an EnemyStatsSO before playing.", this);
            enabled = false;
            return;
        }

        CurrentHealth = stats.MaxHealth;

        // Mass drives physical knockback and enemy-vs-enemy shoving. Steering
        // forces are mass-compensated, so heavier archetypes stay responsive.
        if (body != null)
            body.mass = Mathf.Max(0.05f, stats.Mass);

        // Keep prefab variants free of per-archetype UI wiring: every enemy gets
        // the same floating bar the training dummies use. A bar added by hand
        // (scene or prefab) is detected and left untouched.
        if (showHealthBar && GetComponentInChildren<EnemyHealthBarUI>(true) == null)
            EnemyHealthBarUI.CreateWorldSpace(this);
    }

    protected virtual void Start()
    {
        ResolveTarget();
    }

    protected virtual void Update()
    {
        // Feedback timers keep running while dead so the pop always lands back on the base scale.
        UpdateHitFeedback(Time.deltaTime);

        // GameManager pauses by setting Time.timeScale to 0. Respect it instead
        // of letting timers and steering keep running behind the pause menu.
        if (Time.timeScale == 0f || isDead)
            return;

        EnsureTarget();

        switch (State)
        {
            case EnemyState.Idle:
                UpdateIdle();
                break;
            case EnemyState.Standby:
                UpdateStandby();
                break;
            case EnemyState.Attack:
                UpdateAttack();
                break;
        }
    }

    protected virtual void FixedUpdate()
    {
        if (body == null)
            return;

        if (isDead || Time.timeScale == 0f)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        // While staggered the body is left to the physics engine: the knockback
        // impulse plus linear damping carry it, so it collides, slides and loses
        // momentum like any other Rigidbody2D. Steering resumes when the stun ends.
        if (knockbackTimeRemaining > 0f)
        {
            knockbackTimeRemaining = Mathf.Max(0f, knockbackTimeRemaining - Time.fixedDeltaTime);

            if (knockbackTimeRemaining <= 0f)
                body.linearDamping = 0f;

            return;
        }

        // Velocity matching as an acceleration-limited force instead of a hard
        // velocity write, so external momentum (impulses, enemy collisions) is
        // preserved and blended out over a few physics steps.
        Vector2 velocityError = desiredVelocity - body.linearVelocity;
        bool hasSteering = desiredVelocity.sqrMagnitude > 0.0001f;
        float acceleration = hasSteering ? moveAcceleration : stopAcceleration;
        float maxVelocityChange = Mathf.Max(0f, acceleration) * Time.fixedDeltaTime;
        Vector2 velocityChange = Vector2.ClampMagnitude(velocityError, maxVelocityChange);

        if (velocityChange.sqrMagnitude > 0.000001f && body.mass > 0f)
            body.AddForce(velocityChange * (body.mass / Time.fixedDeltaTime), ForceMode2D.Force);
    }

    /// <summary>
    /// Idle: wander inside the roam radius and watch for the player. Detection
    /// enters Standby exactly once, which is what triggers the "!" indicator.
    /// </summary>
    protected virtual void UpdateIdle()
    {
        if (CanDetectTarget())
        {
            EnterStandby();
            BroadcastAlert();
            return;
        }

        UpdateRoaming();
    }

    /// <summary>
    /// Standby: stop, turn to face the player and hold until the indicator
    /// animation has finished playing. Only then does the enemy commit to
    /// <see cref="EnemyState.Attack"/>, so the "!" is never truncated or spammed.
    /// </summary>
    protected virtual void UpdateStandby()
    {
        if (!IsTargetValid())
        {
            EnterIdle();
            return;
        }

        StopMoving();
        FaceDirection(ToTargetDirection(), standbyTurnSpeed);

        if (!indicatorReported)
        {
            standbyWaitRemaining -= Time.deltaTime;

            if (standbyWaitRemaining > 0f)
                return;

            // No alert UI reported in time: fall through rather than deadlock.
            MarkIndicatorReported();
        }

        if (standbyHoldRemaining > 0f)
        {
            standbyHoldRemaining -= Time.deltaTime;
            return;
        }

        SetState(EnemyState.Attack);
    }

    /// <summary>
    /// Attack: chase the player while out of range, then stop, face and run
    /// <see cref="PerformAttack"/> on cooldown. Staying in this state while
    /// closing the distance (instead of bouncing between chase and attack
    /// states) is what keeps the alert feedback to a single event per alert.
    /// </summary>
    protected virtual void UpdateAttack()
    {
        if (isAttacking)
        {
            StopMoving();
            return;
        }

        if (!IsTargetValid())
        {
            EnterIdle();
            return;
        }

        if (DistanceToTarget > CurrentDeaggroRadius)
        {
            EnterIdle();
            return;
        }

        if (DistanceToTarget > stats.AttackRange)
        {
            ChaseTarget(stats.MoveSpeed);
            return;
        }

        StopMoving();

        // A staggered enemy cannot swing or shoot; heavy shots buy the player
        // a real window instead of being pure cosmetic feedback.
        if (IsKnockedBack)
            return;

        FaceDirection(ToTargetDirection());

        if (!IsAttackReady)
            return;

        StartAttack();
    }

    /// <summary>
    /// Consumes the cooldown and runs the shared wind-up. Movement stays locked
    /// from here until <see cref="PerformAttack"/> returns.
    /// </summary>
    protected void StartAttack()
    {
        ConsumeAttackCooldown();

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        attackRoutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        attackStretchTimeRemaining = attackStretchDuration;
        SetVisualState(EnemyVisualState.Attack);

        if (AttackWindUp > 0f)
            yield return new WaitForSeconds(AttackWindUp);

        if (!isDead && !IsKnockedBack && IsTargetValid())
            PerformAttack();

        isAttacking = false;
        attackRoutine = null;

        if (!isDead)
            SetVisualState(EnemyVisualState.Walk);
    }

    /// <summary>
    /// Archetype-specific attack. Called only when the target is valid, in range
    /// and the cooldown has elapsed.
    /// </summary>
    protected abstract void PerformAttack();

    /// <summary>
    /// Alerted by a neighbour through <see cref="BroadcastAlert"/> or by taking
    /// damage. Never rebroadcasts, which is what stops neighbours from waking
    /// each other in an infinite loop.
    /// </summary>
    public void OnReceiveAlert(Transform alertTarget)
    {
        if (isDead || alertTarget == null)
            return;

        SetTarget(alertTarget);

        // A pack alert can come from further than this enemy's own de-aggro
        // radius; pin the leash before waking so it does not instantly give up.
        ExtendChaseLeash();

        if (State == EnemyState.Idle)
            EnterStandby();
    }

    /// <summary>
    /// Called by <see cref="EnemyAlertUI"/> once the "!" pop animation has
    /// finished. Ends the Standby hold early instead of waiting for the
    /// serialized fallback.
    /// </summary>
    public void OnAlertIndicatorShown()
    {
        if (isDead || indicatorReported || State != EnemyState.Standby)
            return;

        MarkIndicatorReported();
    }

    /// <summary>
    /// Called by <see cref="EnemyAlertUI"/> so Standby waits for the real pop
    /// animation length instead of a guessed fallback.
    /// </summary>
    public void SetAlertIndicatorDuration(float seconds)
    {
        if (seconds <= 0f)
            return;

        alertIndicatorDuration = seconds;
    }

    /// <summary>
    /// Applies a knockback impulse. The Rigidbody2D keeps its existing momentum,
    /// the impulse is scaled by <see cref="EnemyStatsSO.KnockbackResistance"/> and
    /// the archetype's mass, and linear damping bleeds it off over
    /// <paramref name="duration"/>. Steering is suspended for that window, then
    /// resumes, so the enemy never locks up for longer than the stagger.
    /// </summary>
    public void ApplyKnockback(Vector2 direction, float distance, float duration)
    {
        if (isDead || body == null || distance <= 0f || duration <= 0f)
            return;

        if (direction.sqrMagnitude < 0.0001f)
            direction = -ToTargetDirection();

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float resistance = stats != null ? Mathf.Clamp01(stats.KnockbackResistance) : 0f;
        float finalDistance = distance * Mathf.Max(0f, knockbackScale) * (1f - resistance);

        if (finalDistance <= 0.001f)
            return;

        float stagger = Mathf.Max(0.05f, duration);

        // A real impulse: it adds to whatever the body is already doing, so a
        // charging enemy is stopped by a shot from the front instead of having
        // its velocity overwritten. Mass divides the result (heavy archetypes
        // travel less), and the reference distance is defined at mass 1.
        float deltaSpeed = Mathf.Min(
            finalDistance / stagger / Mathf.Max(0.05f, body.mass),
            MaxKnockbackSpeed);

        body.AddForce(direction.normalized * (deltaSpeed * body.mass), ForceMode2D.Impulse);

        // The engine's own damping decays the momentum, so we do not have to
        // integrate a fake knockback velocity ourselves. 1/duration is the rate
        // that makes the slide land close to the requested distance.
        body.linearDamping = 1f / stagger;
        knockbackTimeRemaining = stagger;
    }

    /// <summary>
    /// Applies damage from the player. Enemies damaged while idle turn toward the
    /// shooter (the player), show the "!" and broadcast the alert once, so a
    /// silent long-range hit still wakes the pack.
    /// </summary>
    public void TakeDamage(float amount)
    {
        TakeDamage(new DamageInfo(amount, DamageMode.Default));
    }

    public void TakeDamage(DamageInfo damage)
    {
        if (damage.Amount <= 0f || isDead)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage.Amount);
        HealthChanged?.Invoke(this, CurrentHealth, MaxHealth);
        PlayHitFeedback();

        if (showDamageText)
            FloatingDamageTextSystem.Spawn(GetDamageTextPosition(), damage);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(HitSound);

        if (CurrentHealth <= 0f)
        {
            Die();
            return;
        }

        // Stagger before waking up so the hit visibly lands on the same frame.
        if (damage.HasKnockback)
            ApplyKnockback(damage.KnockbackDirection, damage.KnockbackDistance, damage.KnockbackDuration);

        // A hit always commits this enemy, even from outside detection range.
        // Resolve the target first (a projectile carries no attacker reference),
        // then pin the chase leash past the firing distance before the state
        // change, otherwise UpdateAttack de-aggros on the very next frame.
        if (!IsTargetValid())
            ResolveTarget();

        if (!IsTargetValid())
            return;

        ExtendChaseLeash();

        if (State != EnemyState.Idle)
            return;

        EnterStandby();
        BroadcastAlert();
    }

    /// <summary>
    /// Shared death handling: stop, disable the collider so bullets pass
    /// through, notify listeners, then remove the object after a short delay so
    /// death effects can play.
    /// </summary>
    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;

        StopMoving();
        desiredVelocity = Vector2.zero;
        knockbackTimeRemaining = 0f;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.linearDamping = 0f;
        }

        if (bodyCollider != null)
            bodyCollider.enabled = false;

        SetState(EnemyState.Dead);
        Died?.Invoke(this);

        Vector3 deathPosition = visualRenderer != null ? visualRenderer.bounds.center : transform.position;
        KillEvents.RaiseEnemyKilled(deathPosition);
        HitParticles.SmokeBurst(deathPosition);
        HitParticles.SoulEscape(deathPosition);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(DeathSound);

        Destroy(gameObject, Mathf.Max(0f, deathDestroyDelay));
    }

    protected virtual void OnDisable()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        isAttacking = false;
        desiredVelocity = Vector2.zero;
        knockbackTimeRemaining = 0f;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.linearDamping = 0f;
        }
    }

    /// <summary>
    /// One-shot alert propagation. Uses the non-alloc overlap so spotting the
    /// player does not create GC spikes. Only idle neighbours react, and
    /// <see cref="OnReceiveAlert"/> does not broadcast again.
    /// </summary>
    private void BroadcastAlert()
    {
        if (stats == null || stats.AlertBroadcastRadius <= 0f || target == null)
            return;

        // An unassigned mask would otherwise alert nobody. Scanning everything
        // is safe here because hits are filtered to EnemyBase components.
        int mask = enemyLayerMask.value != 0 ? enemyLayerMask.value : Physics2D.AllLayers;

        int count = OverlapCircleMasked(
            transform.position, stats.AlertBroadcastRadius, alertHits, mask);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = alertHits[i];
            if (hit == null)
                continue;

            EnemyBase neighbour = hit.GetComponentInParent<EnemyBase>();
            if (neighbour == null || neighbour == this)
                continue;

            neighbour.OnReceiveAlert(target);
        }
    }

    /// <summary>
    /// Non-allocating layer-masked overlap query. Uses the modern
    /// <see cref="Physics2D.OverlapCircle(Vector2, float, ContactFilter2D, Collider2D[])"/>
    /// overload with a reused result array instead of the deprecated NonAlloc method.
    /// </summary>
    protected int OverlapCircleMasked(Vector2 point, float radius, Collider2D[] results, int layerMask)
    {
        ContactFilter2D filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = layerMask,
            useTriggers = true
        };

        return Physics2D.OverlapCircle(point, radius, filter, results);
    }

    /// <summary>Moves toward the target at <paramref name="speed"/> while avoiding walls.</summary>
    protected void ChaseTarget(float speed)
    {
        if (!IsTargetValid())
            return;

        Vector2 direction = ToTargetDirection();
        SetMoveDirection(direction, speed);
        FaceDirection(direction);
    }

    /// <summary>Applies obstacle avoidance and stores the velocity for FixedUpdate.</summary>
    protected void SetMoveDirection(Vector2 direction, float speed)
    {
        if (isDead || direction.sqrMagnitude < 0.0001f || speed <= 0f)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        desiredVelocity = ApplyObstacleAvoidance(direction.normalized) * speed;
    }

    /// <summary>
    /// Clears the steering target. The body brakes at
    /// <see cref="stopAcceleration"/> instead of teleporting to zero velocity, so
    /// knockback momentum and collision shoves are preserved.
    /// </summary>
    protected void StopMoving()
    {
        desiredVelocity = Vector2.zero;
    }

    /// <summary>Unit direction from this enemy to the player (zero when unavailable).</summary>
    protected Vector2 ToTargetDirection()
    {
        if (target == null)
            return Vector2.zero;

        Vector2 delta = (Vector2)target.position - (Vector2)transform.position;
        return delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.zero;
    }

    /// <summary>
    /// Rotates the visual root on the Z axis (2D equivalent of the 3D Y-axis
    /// turn). Pass <paramref name="degreesPerSecond"/> 0 to snap instantly.
    /// </summary>
    protected void FaceDirection(Vector2 direction, float degreesPerSecond = 0f)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return;

        // Default: upright sprite, mirror only. No 360° spin.
        if (!rotateVisual)
        {
            // A near-vertical aim keeps the last facing instead of flickering.
            if (visualRenderer != null && Mathf.Abs(direction.x) > FacingFlipDeadzone)
                visualRenderer.flipX = direction.x < 0f;

            return;
        }

        Transform visual = visualRoot != null ? visualRoot : transform;
        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float angle = degreesPerSecond > 0f
            ? Mathf.MoveTowardsAngle(visual.eulerAngles.z, targetAngle, degreesPerSecond * Time.deltaTime)
            : targetAngle;

        // The sprite's local right axis points at the target. Author enemy art
        // facing right, or use a Visual child with the art rotated to match.
        visual.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>Angle between the visual's right axis and <paramref name="direction"/>.</summary>
    protected float GetFacingAngle(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return 0f;

        // Flipping is instantaneous, so a non-rotating visual is always "facing".
        if (!rotateVisual)
            return 0f;

        Transform visual = visualRoot != null ? visualRoot : transform;
        return Vector2.Angle(visual.right, direction);
    }

    /// <summary>
    /// 2D line-of-sight test. Returns true when no collider on
    /// <see cref="obstacleLayerMask"/> blocks the segment. Leave the mask empty
    /// to treat every shot as unobstructed.
    /// </summary>
    protected bool HasLineOfSight(Vector2 origin, Vector2 direction, float distance)
    {
        if (obstacleLayerMask.value == 0 || distance <= 0f || direction.sqrMagnitude < 0.0001f)
            return true;

        RaycastHit2D hit = Physics2D.Raycast(
            origin, direction.normalized, distance, obstacleLayerMask.value);

        return hit.collider == null;
    }

    /// <summary>
    /// True when the player is inside the detection radius with no wall in the
    /// way. Override for enemies that should sense through walls.
    /// </summary>
    protected virtual bool CanDetectTarget()
    {
        if (stats == null || !IsTargetValid())
            return false;

        if (DistanceToTarget > stats.DetectionRadius)
            return false;

        return HasLineOfSight(transform.position, ToTargetDirection(), DistanceToTarget);
    }

    /// <summary>Marks the cooldown as consumed. Called immediately before PerformAttack.</summary>
    protected void ConsumeAttackCooldown()
    {
        nextAttackTime = Time.time + Mathf.Max(0.05f, stats.AttackCooldown);
    }

    /// <summary>
    /// Deals one hit and pushes the receiver away, with the distance scaled by
    /// the damage. Targets without <see cref="IDamageableWithInfo"/> still take
    /// the damage and simply ignore the push.
    /// </summary>
    protected void DealDamage(IDamageable target, float amount, Vector2 direction)
    {
        if (target == null || amount <= 0f)
            return;

        if (target is IDamageableWithInfo detailed)
        {
            detailed.TakeDamage(new DamageInfo(
                amount, DamageMode.Default, direction,
                amount * KnockbackPerDamage, HitKnockbackDuration));
            return;
        }

        target.TakeDamage(amount);
    }

    /// <summary>Central state transition; enforces the dead guard and raises the UI event once.</summary>
    protected void SetState(EnemyState newState)
    {
        if (isDead && newState != EnemyState.Dead)
            return;

        if (State == newState)
            return;

        State = newState;

        // Attack drives its own movement; every other state holds position.
        if (newState != EnemyState.Attack)
            StopMoving();

        StateChanged?.Invoke(State);

        switch (newState)
        {
            case EnemyState.Dead:
                SetVisualState(EnemyVisualState.Die);
                break;
            case EnemyState.Attack:
                SetVisualState(EnemyVisualState.Walk);
                break;
            default:
                SetVisualState(EnemyVisualState.Idle);
                break;
        }
    }

    /// <summary>Enters the one-shot alert reaction. The "!" fires from this transition only.</summary>
    protected void EnterStandby()
    {
        indicatorReported = false;
        standbyWaitRemaining = Mathf.Max(0f, alertIndicatorDuration);
        standbyHoldRemaining = 0f;

        StopMoving();
        SetState(EnemyState.Standby);
    }

    protected void EnterIdle()
    {
        StopMoving();
        ResetRoaming();

        // Giving up clears any damage/alert leash so the next wake uses the stat asset's value.
        chaseLeashOverride = 0f;

        // Stagger pack re-entry so alerted enemies do not all turn in unison.
        roamWaitUntil = Time.time + UnityEngine.Random.Range(0f, 0.4f);

        SetState(EnemyState.Idle);
    }

    /// <summary>
    /// Pins the chase leash to the distance the enemy was hit/alerted from plus
    /// <see cref="aggroLeashBuffer"/>. Damage therefore overrides detection range without
    /// making the enemy chase forever once the player escapes the new leash.
    /// </summary>
    private void ExtendChaseLeash()
    {
        if (stats == null || !IsTargetValid())
            return;

        float hitDistance = DistanceToTarget;
        if (float.IsInfinity(hitDistance) || float.IsNaN(hitDistance))
            return;

        chaseLeashOverride = Mathf.Max(chaseLeashOverride, hitDistance + Mathf.Max(0f, aggroLeashBuffer));
    }

    /// <summary>Marks the indicator as played and starts the short pre-chase beat.</summary>
    private void MarkIndicatorReported()
    {
        indicatorReported = true;
        standbyHoldRemaining = Mathf.Max(0f, standbyHoldDuration);
    }

    // ------------------------------------------------------------------
    // Idle roaming
    // ------------------------------------------------------------------

    private void UpdateRoaming()
    {
        if (stats == null || stats.RoamRadius <= 0f || stats.RoamSpeedMultiplier <= 0f)
        {
            StopMoving();
            return;
        }

        if (Time.time < roamWaitUntil)
        {
            StopMoving();
            return;
        }

        if (!hasRoamDestination)
        {
            if (!TryPickRoamDestination())
            {
                StopMoving();
                roamWaitUntil = Time.time + 0.5f;
                return;
            }
        }

        Vector2 here = transform.position;
        Vector2 delta = roamDestination - here;

        // Arrived, or the point became unreachable (stuck behind a wall).
        if (delta.sqrMagnitude <= RoamArriveDistance * RoamArriveDistance || Time.time >= roamDeadline)
        {
            StopMoving();
            hasRoamDestination = false;
            roamWaitUntil = Time.time + stats.RoamPause * UnityEngine.Random.Range(0.6f, 1.4f);
            return;
        }

        SetMoveDirection(delta, stats.MoveSpeed * stats.RoamSpeedMultiplier);
        FaceDirection(delta);
    }

    /// <summary>
    /// Picks a random point inside the roam circle that is not behind a wall.
    /// A handful of attempts is enough in the arena; failing simply retries soon.
    /// </summary>
    private bool TryPickRoamDestination()
    {
        float radius = Mathf.Max(0.1f, stats.RoamRadius);

        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector2 candidate = homePosition + UnityEngine.Random.insideUnitCircle * radius;
            Vector2 direction = candidate - (Vector2)transform.position;
            float distance = direction.magnitude;

            if (distance <= RoamArriveDistance)
                continue;

            if (!HasLineOfSight(transform.position, direction / distance, distance))
                continue;

            roamDestination = candidate;
            hasRoamDestination = true;

            float speed = Mathf.Max(0.01f, stats.MoveSpeed * stats.RoamSpeedMultiplier);
            roamDeadline = Time.time + distance / speed + 0.75f;
            return true;
        }

        return false;
    }

    private void ResetRoaming()
    {
        hasRoamDestination = false;
        roamWaitUntil = 0f;
        roamDeadline = 0f;
    }

    // ------------------------------------------------------------------
    // Target handling
    // ------------------------------------------------------------------

    /// <summary>
    /// Finds the player. The serialized override wins so a scene can point at a
    /// specific target; otherwise the active PlayerStats is used.
    /// </summary>
    protected bool ResolveTarget()
    {
        Transform candidate = playerTarget;

        if (candidate == null)
        {
            PlayerStats player = FindAnyObjectByType<PlayerStats>();
            if (player != null)
                candidate = player.transform;
        }

        if (candidate == null)
            return false;

        IDamageable damageable = candidate.GetComponentInParent<IDamageable>();
        if (damageable != null && !damageable.IsAlive)
            return false;

        SetTarget(candidate);
        return true;
    }

    protected void SetTarget(Transform newTarget)
    {
        target = newTarget;
        targetDamageable = newTarget != null ? newTarget.GetComponentInParent<IDamageable>() : null;
    }

    /// <summary>True while the target exists, is active and still alive.</summary>
    protected bool IsTargetValid()
    {
        if (target == null)
            return false;

        if (!target.gameObject.activeInHierarchy)
        {
            SetTarget(null);
            return false;
        }

        if (targetDamageable != null && !targetDamageable.IsAlive)
        {
            SetTarget(null);
            return false;
        }

        return true;
    }

    private void EnsureTarget()
    {
        if (IsTargetValid())
            return;

        if (Time.time < nextTargetScanTime)
            return;

        nextTargetScanTime = Time.time + TargetScanInterval;
        ResolveTarget();
    }

    /// <summary>
    /// Circle-cast steering: when a wall is directly ahead, blend in the wall's
    /// tangent so the enemy slides along it instead of grinding to a halt.
    /// Rigidbody2D collisions still provide the hard stop.
    /// </summary>
    private Vector2 ApplyObstacleAvoidance(Vector2 desired)
    {
        if (obstacleLayerMask.value == 0 || bodyCollider == null)
            return desired;

        float radius = GetBodyRadius();
        RaycastHit2D hit = Physics2D.CircleCast(
            transform.position, radius, desired, avoidanceLookAhead, obstacleLayerMask.value);

        if (hit.collider == null)
            return desired;

        Vector2 tangent = Vector2.Perpendicular(hit.normal);

        // Pick the tangent that keeps the enemy moving toward its goal. A
        // head-on approach gives a dot near zero where per-frame noise would
        // flip the side, so keep the last one until the geometry clears up.
        float side = Vector2.Dot(tangent, desired);

        if (Mathf.Abs(side) > 0.05f)
            avoidanceSide = Mathf.Sign(side);

        if (avoidanceSide < 0f)
            tangent = -tangent;

        return (desired + tangent * avoidanceStrength).normalized;
    }

    private float GetBodyRadius()
    {
        if (bodyCollider is CircleCollider2D circle)
        {
            float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            return Mathf.Max(0.05f, circle.radius * scale);
        }

        if (bodyCollider is BoxCollider2D box)
        {
            float scaleX = Mathf.Abs(transform.lossyScale.x);
            float scaleY = Mathf.Abs(transform.lossyScale.y);
            return Mathf.Max(0.05f, Mathf.Min(box.size.x * scaleX, box.size.y * scaleY) * 0.5f);
        }

        Bounds bounds = bodyCollider.bounds;
        return Mathf.Max(0.05f, Mathf.Min(bounds.extents.x, bounds.extents.y));
    }

    private void ResolveVisualRoot()
    {
        if (visualRoot == null)
        {
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
                visualRoot = sprite.transform;
        }

        if (visualRoot != null && visualRenderer == null)
            visualRenderer = visualRoot.GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// Drives the sprite flipbook when the enemy has an <see cref="EnemySpriteAnimator"/>
    /// (the real art), and falls back to the color placeholder for archetypes
    /// that still only have the white square.
    /// </summary>
    protected void SetVisualState(EnemyVisualState state)
    {
        VisualState = state;

        if (visualAnimator != null && visualAnimator.HasClips)
            visualAnimator.Play(state);

        ApplyVisualColor();
    }

    /// <summary>Starts the red flash and the scale pop for one incoming hit.</summary>
    private void PlayHitFeedback()
    {
        hitFlashTimeRemaining = hitFlashDuration;
        hitScaleTimeRemaining = hitScaleDuration;
        ApplyVisualColor();

        if (visualRenderer != null)
            HitParticles.Burst(visualRenderer.bounds.center, hitFlashColor);
    }

    /// <summary>
    /// Decays the hit tint and writes one scale per frame: hit pop, walk/idle
    /// squash and the attack stretch compose so they cannot fight over localScale.
    /// </summary>
    private void UpdateHitFeedback(float deltaTime)
    {
        if (hitFlashTimeRemaining > 0f)
        {
            hitFlashTimeRemaining = Mathf.Max(0f, hitFlashTimeRemaining - deltaTime);
            ApplyVisualColor();
        }

        if (visualRenderer == null)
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

        if (!isDead)
        {
            if (attackStretchTimeRemaining > 0f)
            {
                attackStretchTimeRemaining = Mathf.Max(0f, attackStretchTimeRemaining - deltaTime);
                float progress = 1f - attackStretchTimeRemaining / Mathf.Max(0.01f, attackStretchDuration);
                float stretch = attackStretch * Mathf.Sin(progress * Mathf.PI);
                squash.x *= 1f - stretch * 0.5f;
                squash.y *= 1f + stretch;
            }
            else if (body != null && body.linearVelocity.sqrMagnitude > 0.04f)
            {
                float bounce = Mathf.Sin(Time.time * walkSquashFrequency * Mathf.PI * 2f);
                squash.x *= 1f - walkSquash * 0.5f * bounce;
                squash.y *= 1f + walkSquash * bounce;
            }
            else
            {
                float breath = Mathf.Sin(Time.time * idleBreathFrequency * Mathf.PI * 2f);
                squash.x *= 1f - idleBreath * 0.5f * breath;
                squash.y *= 1f + idleBreath * breath;
            }
        }

        visualRenderer.transform.localScale = new Vector3(
            visualBaseScale.x * squash.x * pop,
            visualBaseScale.y * squash.y * pop,
            visualBaseScale.z * pop);
    }

    /// <summary>Writes the state tint with the hit flash blended over it.</summary>
    private void ApplyVisualColor()
    {
        if (!tintStateColors || visualRenderer == null)
            return;

        float strength = hitFlashDuration > 0f ? hitFlashTimeRemaining / hitFlashDuration : 0f;
        visualRenderer.color = Color.Lerp(TintFor(VisualState), hitFlashColor, Mathf.Clamp01(strength));
    }

    private Color TintFor(EnemyVisualState state)
    {
        // Sprite-animated enemies are authored in full color; only the hit flash tints them.
        if (visualAnimator != null && visualAnimator.HasClips)
            return Color.white;

        switch (state)
        {
            case EnemyVisualState.Walk:
                return walkColor;
            case EnemyVisualState.Attack:
                return attackColor;
            case EnemyVisualState.Die:
                return dieColor;
            default:
                return idleColor;
        }
    }

    private Vector3 GetDamageTextPosition()
    {
        if (bodyCollider == null)
            return transform.position + Vector3.up * 0.5f + damageTextOffset;

        Bounds bounds = bodyCollider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y, transform.position.z) + damageTextOffset;
    }

    /// <summary>
    /// Scene-view tuning aids: green = roam circle around the spawn point,
    /// yellow = detection, orange = alert broadcast, red = attack range.
    /// Drawn on the XY plane to match the 2D gameplay.
    /// </summary>
    protected virtual void OnDrawGizmosSelected()
    {
        if (!drawGizmos || stats == null)
            return;

        Vector3 center = transform.position;
        Vector3 home = Application.isPlaying ? (Vector3)homePosition : center;

        Gizmos.color = new Color(0.35f, 0.9f, 0.45f, 1f);
        DrawRadiusCircle(home, stats.RoamRadius);

        Gizmos.color = Color.yellow;
        DrawRadiusCircle(center, stats.DetectionRadius);

        Gizmos.color = new Color(1f, 0.55f, 0.05f, 1f);
        DrawRadiusCircle(center, stats.AlertBroadcastRadius);

        Gizmos.color = Color.red;
        DrawRadiusCircle(center, stats.AttackRange);
    }

    protected static void DrawRadiusCircle(Vector3 center, float radius)
    {
        if (radius <= 0f)
            return;

        const int segments = 48;
        float step = Mathf.PI * 2f / segments;
        Vector3 previous = center + new Vector3(radius, 0f, 0f);

        for (int i = 1; i <= segments; i++)
        {
            float angle = step * i;
            Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
