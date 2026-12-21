using System;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Logic;

[Obsolete]
public readonly struct DamageInfo
{
    public int Amount { get; }
    public Vector2 SourcePosition { get; }
    public float KnockbackSpeed { get; }
    public float KnockbackDuration { get; }
    public float InvulnerabilityOverride { get; }

    public DamageInfo(int amount, Vector2 sourcePos, float knockbackSpeed = 16f, float knockbackDuration = 0.18f, float invulnerabilityOverride = 0f)
    {
        Amount = amount;
        SourcePosition = sourcePos;
        KnockbackSpeed = knockbackSpeed;
        KnockbackDuration = knockbackDuration;
        InvulnerabilityOverride = invulnerabilityOverride;
    }
}

public interface IDamageSource
{
    DamageInfo CreateDamageInfo();
}
