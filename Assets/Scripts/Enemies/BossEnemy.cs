using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Final-boss archetype: ranged only. While attacking it holds a mid distance,
/// orbits sideways and fires fast projectiles instead of charging the player,
/// so the fight reads as a bullet-hell duel rather than a melee rush.
///
/// The boss is spawned at runtime by <see cref="BossEncounter"/> (no scene or
/// prefab wiring needed); that encounter injects the tuning through
/// <see cref="Configure"/> before Awake runs.
/// </summary>
public class BossEnemy : EnemyBase
{
    [Header("Boss Movement")]
    [Tooltip("Distance the boss tries to keep from the player. Closer than this and it backs off.")]
    [Min(1f)]
    [SerializeField] private float preferredRange = 6f;

    [Tooltip("Distance band around preferredRange where the boss orbits instead of closing in or backing off.")]
    [Min(0f)]
    [SerializeField] private float rangeTolerance = 1.2f;

    [Tooltip("Fraction of MoveSpeed used while orbiting the player.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float strafeSpeedMultiplier = 0.75f;

    [Tooltip("Seconds before the orbit direction flips. Longer is more predictable.")]
    [Min(0.2f)]
    [SerializeField] private float strafeFlipInterval = 6f;

    [Header("Idle / Rest Cycle")]
    [Tooltip("Seconds the boss keeps attacking before it stops for an idle breather.")]
    [Min(1f)]
    [SerializeField] private float attackPhaseDuration = 4.5f;

    [Tooltip("Seconds the boss stands still and does not shoot between attack phases.")]
    [Min(0f)]
    [SerializeField] private float restDuration = 1.4f;

    [Header("Summons")]
    [Tooltip("How many minions the boss may summon at the start of one idle breather. Chooses 1..N randomly.")]
    [Range(0, 3)]
    [SerializeField] private int summonsPerRest = 2;

    [Tooltip("Live minions allowed at once. Further summons are skipped until some die.")]
    [Min(0)]
    [SerializeField] private int maxLiveMinions = 3;

    [Tooltip("Radius around the boss where minions appear.")]
    [Min(0f)]
    [SerializeField] private float summonRadius = 2.5f;

    [Header("Boss Shot")]
    [Min(1f)]
    [SerializeField] private float shotSpeed = 10f;

    [Min(0.1f)]
    [SerializeField] private float shotLifetime = 4f;

    [Min(0.05f)]
    [SerializeField] private float shotSize = 0.48f;

    [Min(0f)]
    [SerializeField] private float muzzleOffset = 1.9f;

    [Tooltip("How close the body must face the player before a shot is fired.")]
    [Range(0f, 45f)]
    [SerializeField] private float aimToleranceDegrees = 12f;

    private static Sprite solidSprite;

    private readonly List<EnemyBase> minions = new List<EnemyBase>();
    private float strafeTimer;
    private int strafeSign = 1;
    private float fightEnableTime = float.PositiveInfinity;
    private float attackPhaseRemaining;
    private float restRemaining;
    private bool warnedMissingCatalog;

    /// <summary>True while the idle breather between attack phases is running.</summary>
    public bool IsResting => restRemaining > 0f;

    /// <summary>1-unit white square shared by the boss body and its bullets.</summary>
    public static Sprite SolidSprite
    {
        get
        {
            if (solidSprite == null)
                solidSprite = EnemyShots.SolidSprite;

            return solidSprite;
        }
    }

    /// <summary>Short wind-up keeps the fire rate high while leaving the red attack tint readable.</summary>
    protected override float AttackWindUp => 0.12f;

    protected override string AttackSound => AudioNames.Boss_Attack;
    protected override string HitSound => AudioNames.Boss_Hit;
    protected override string DeathSound => AudioNames.Boss_Die;

    /// <summary>Called by the runtime spawner while the object is still inactive.</summary>
    public void Configure(EnemyStatsSO runtimeStats)
    {
        SetStatsForRuntime(runtimeStats);

        // Same colour-placeholder language as PlayerVisualState: idle base,
        // brighter walk tint and a red attack flash.
        SetStateColors(
            new Color(0.78f, 0.42f, 0.95f, 1f),
            new Color(1f, 0.35f, 0.4f, 1f),
            new Color(0.25f, 0.1f, 0.3f, 1f));

        attackPhaseRemaining = attackPhaseDuration;
    }

    /// <summary>
    /// Starts the fight. Until this is called (and for <paramref name="delay"/>
    /// seconds after it) the boss stays in its Idle state: it stops moving and
    /// does not shoot, which is what the intro close-up shows.
    /// </summary>
    public void BeginFight(float delay = 0f)
    {
        fightEnableTime = Time.time + Mathf.Max(0f, delay);
        attackPhaseRemaining = attackPhaseDuration;
        restRemaining = 0f;
    }

    /// <summary>The boss ignores the player while idle, so the cutscene stays calm.</summary>
    protected override bool CanDetectTarget()
    {
        return Time.time >= fightEnableTime && base.CanDetectTarget();
    }

    /// <summary>
    /// Attack: keep the fight at range, orbit the player and fire on cooldown.
    /// Movement is not locked while a shot is in flight, which is what makes
    /// the boss feel mobile instead of stopping to shoot. Every
    /// <see cref="attackPhaseDuration"/> it takes an idle breather, so the
    /// pattern stays readable and the player gets a window to breathe.
    /// </summary>
    protected override void UpdateAttack()
    {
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

        Vector2 toTarget = ToTargetDirection();
        if (toTarget.sqrMagnitude < 0.0001f)
        {
            StopMoving();
            return;
        }

        // Idle breather: stop, face the player, show the idle tint.
        if (restRemaining > 0f)
        {
            restRemaining = Mathf.Max(0f, restRemaining - Time.deltaTime);
            StopMoving();
            FaceDirection(toTarget);
            SetVisualState(EnemyVisualState.Idle);

            if (restRemaining <= 0f)
                attackPhaseRemaining = attackPhaseDuration;

            return;
        }

        attackPhaseRemaining -= Time.deltaTime;
        if (attackPhaseRemaining <= 0f)
        {
            restRemaining = restDuration;
            StopMoving();
            SetVisualState(EnemyVisualState.Idle);
            SummonMinions();
            return;
        }

        strafeTimer += Time.deltaTime;
        if (strafeTimer >= strafeFlipInterval)
        {
            strafeTimer = 0f;
            strafeSign = -strafeSign;
        }

        float distance = DistanceToTarget;
        float speed = Stats.MoveSpeed;

        // Predictable movement: straight in, straight out, or a steady orbit.
        Vector2 move;
        if (distance > preferredRange + rangeTolerance)
            move = toTarget;
        else if (distance < preferredRange - rangeTolerance)
            move = -toTarget;
        else
        {
            move = Vector2.Perpendicular(toTarget) * strafeSign;
            speed *= strafeSpeedMultiplier;
        }

        SetMoveDirection(move, speed);
        FaceDirection(toTarget);

        if (!IsAttacking)
            SetVisualState(EnemyVisualState.Walk);

        if (distance > Stats.AttackRange)
            return;

        // A staggered boss cannot shoot; heavy hits buy the player a real window.
        if (IsKnockedBack || !IsAttackReady)
            return;

        if (GetFacingAngle(toTarget) > aimToleranceDegrees)
            return;

        StartAttack();
    }

    /// <summary>Spawns a random wave of prefab minions during the idle breather.</summary>
    private void SummonMinions()
    {
        if (summonsPerRest <= 0 || maxLiveMinions <= 0)
            return;

        BossMinionCatalog catalog = Resources.Load<BossMinionCatalog>(BossMinionCatalog.ResourcePath);

        if (catalog == null || !catalog.HasPrefabs)
        {
            if (!warnedMissingCatalog)
            {
                Debug.LogWarning(
                    $"{name}: no BossMinionCatalog at Resources/{BossMinionCatalog.ResourcePath}.",
                    this);
                warnedMissingCatalog = true;
            }

            return;
        }

        PruneMinions();

        int room = maxLiveMinions - minions.Count;
        if (room <= 0)
            return;

        int count = Mathf.Min(room, Random.Range(1, summonsPerRest + 1));

        for (int i = 0; i < count; i++)
        {
            EnemyBase prefab = catalog.GetRandomPrefab();
            if (prefab == null)
                continue;

            // Ring spawn keeps minions out of the boss's own collider.
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(1.2f, Mathf.Max(1.2f, summonRadius));
            Vector2 spawn = (Vector2)transform.position
                + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            EnemyBase minion = Instantiate(prefab, spawn, Quaternion.identity);

            minions.Add(minion);
            minion.Died += HandleMinionDied;
        }
    }

    private void HandleMinionDied(EnemyBase minion)
    {
        minion.Died -= HandleMinionDied;
        minions.Remove(minion);
    }

    private void PruneMinions()
    {
        for (int i = minions.Count - 1; i >= 0; i--)
        {
            EnemyBase minion = minions[i];

            if (minion != null && !minion.IsDead)
                continue;

            if (minion != null)
                minion.Died -= HandleMinionDied;

            minions.RemoveAt(i);
        }
    }

    protected override void OnDisable()
    {
        foreach (EnemyBase minion in minions)
        {
            if (minion != null)
                minion.Died -= HandleMinionDied;
        }

        minions.Clear();
        base.OnDisable();
    }

    /// <summary>Spawns one high-speed bullet toward the player from the muzzle.</summary>
    protected override void PerformAttack()
    {
        if (!IsTargetValid())
            return;

        Vector2 origin = (Vector2)transform.position + ToTargetDirection() * muzzleOffset;
        Vector2 direction = (Vector2)Target.position - origin;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        EnemyShots.Spawn(
            Stats.AttackDamage, origin, direction, shotSpeed, shotSize, shotLifetime, gameObject);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AttackSound);
    }
}
