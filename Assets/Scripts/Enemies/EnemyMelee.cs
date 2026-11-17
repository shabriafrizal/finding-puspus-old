using UnityEngine;

/// <summary>
/// Standard melee enemy. All chasing, wall avoidance, range checks and state
/// transitions live in <see cref="EnemyBase"/>; this archetype only resolves
/// the hit when the attack timer fires.
///
/// Use a moderate health/speed stat asset (for example 40 HP, 2.8 m/s). The
/// same component is also the parent of <see cref="EnemyTanker"/>, which
/// replaces the single-target hit with a wind-up slam.
/// </summary>
public class EnemyMelee : EnemyBase
{
    [Header("Melee")]
    [Tooltip("Optional swing sound. Played only when an attack actually connects.")]
    [SerializeField] private AudioClip attackSFX;

    /// <summary>
    /// Deals one hit to the cached player damageable. The base class has already
    /// stopped the enemy and turned it toward the target before calling this.
    /// </summary>
    protected override void PerformAttack()
    {
        if (HitOnAnimationEvent)
            return;

        DealDamageNow();
    }

    /// <summary>
    /// Hit frame hook. Add an Animation Event on the attack clip that calls
    /// this method, and tick "Hit On Animation Event" on the enemy.
    /// </summary>
    public void AnimationDealDamage()
    {
        DealDamageNow();
    }

    private void DealDamageNow()
    {
        if (!IsTargetValid() || DistanceToTarget > Stats.AttackRange)
            return;

        // Face one last time in case the player circled during the cooldown.
        FaceDirection(ToTargetDirection());

        IDamageable damageable = TargetDamageable;
        if (damageable == null || !damageable.IsAlive)
            return;

        DealDamage(damageable, Stats.AttackDamage, ToTargetDirection());

        if (AudioManager.Instance != null && attackSFX != null)
            AudioManager.Instance.PlaySFX(attackSFX);
    }
}
