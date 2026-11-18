/// <summary>
/// Anything a projectile can damage. Keeping this tiny makes it easy to add
/// enemy types later without changing the projectile.
/// </summary>
public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(float amount);
}

/// <summary>
/// Optional extension for enemies that can react to critical hits. Projectiles
/// use this when available and fall back to <see cref="IDamageable.TakeDamage(float)"/>
/// otherwise, so older enemies keep working.
/// </summary>
public interface IDamageableWithInfo
{
    void TakeDamage(DamageInfo damage);
}

/// <summary>
/// Marks a damageable that absorbs the hit instead of letting a piercing
/// projectile continue. <see cref="Projectile"/> stops after damaging it.
/// </summary>
public interface IProjectileBlocker
{
}
