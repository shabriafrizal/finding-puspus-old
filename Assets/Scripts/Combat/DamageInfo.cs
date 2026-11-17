using UnityEngine;

/// <summary>Presentation mode for one damage event.</summary>
public enum DamageMode
{
    Default,
    Critical
}

/// <summary>
/// Damage payload used by enemies that implement
/// <see cref="IDamageableWithInfo"/>. Keeping the amount, mode and the optional
/// knockback together lets the enemy decide how to react without the projectile
/// needing to know about enemy movement.
///
/// Knockback is optional: every existing constructor still builds a payload
/// with no push, so older call sites keep compiling and behaving as before.
/// </summary>
public readonly struct DamageInfo
{
    public DamageInfo(float amount, DamageMode mode)
        : this(amount, mode, Vector2.zero, 0f, 0f)
    {
    }

    public DamageInfo(float amount)
        : this(amount, DamageMode.Default)
    {
    }

    /// <summary>Payload without an explicit push direction; the receiver derives one.</summary>
    public DamageInfo(float amount, DamageMode mode, float knockbackDistance, float knockbackDuration)
        : this(amount, mode, Vector2.zero, knockbackDistance, knockbackDuration)
    {
    }

    /// <param name="knockbackDirection">Direction to push the receiver. Zero lets the receiver decide.</param>
    /// <param name="knockbackDistance">World units to move the receiver. Zero disables knockback.</param>
    /// <param name="knockbackDuration">Seconds the push takes to decay. Zero disables knockback.</param>
    public DamageInfo(float amount, DamageMode mode, Vector2 knockbackDirection,
        float knockbackDistance, float knockbackDuration)
    {
        Amount = amount;
        Mode = mode;
        KnockbackDirection = knockbackDirection;
        KnockbackDistance = Mathf.Max(0f, knockbackDistance);
        KnockbackDuration = Mathf.Max(0f, knockbackDuration);
    }

    public float Amount { get; }
    public DamageMode Mode { get; }
    public bool IsCritical => Mode == DamageMode.Critical;

    /// <summary>Requested push direction. Zero means "away from the attacker".</summary>
    public Vector2 KnockbackDirection { get; }

    /// <summary>Requested push distance in world units (before the receiver's resistance).</summary>
    public float KnockbackDistance { get; }

    /// <summary>Seconds the push lasts before its velocity decays to zero.</summary>
    public float KnockbackDuration { get; }

    /// <summary>True when this payload asks the receiver to be pushed.</summary>
    public bool HasKnockback => KnockbackDistance > 0f && KnockbackDuration > 0f;
}
