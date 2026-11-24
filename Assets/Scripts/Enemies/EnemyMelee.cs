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
    protected override string AttackSound => AudioNames.Melee_Attack;
    protected override string HitSound => AudioNames.Melee_Hit;
    protected override string DeathSound => AudioNames.Melee_Die;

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

        // Sound plays only when the hit connects, so a whiffed swing stays silent.
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AttackSound);
    }
}
