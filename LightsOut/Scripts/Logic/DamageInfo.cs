using System;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Logic;

// Describes one hit: how much damage, where it came from, and how hard it pushes back.
[Obsolete]
public readonly struct DamageInfo
{
    public int Amount { get; }
    public Vector2 SourcePosition { get; }
    public float KnockbackSpeed { get; }
    public float KnockbackDuration { get; }
    public float InvulnerabilityOverride { get; }

    public DamageInfo(int amount, Vector2 sourcePos, float knockbackSpeed = 16f,
        float knockbackDuration = 0.18f, float invulnerabilityOverride = 0f)
    {
        Amount = amount;
        SourcePosition = sourcePos;
        KnockbackSpeed = knockbackSpeed;
        KnockbackDuration = knockbackDuration;
        InvulnerabilityOverride = invulnerabilityOverride;
    }
}

// Anything that can hurt the player (enemy, trap...) implements this.
public interface IDamageSource
{
    DamageInfo CreateDamageInfo();
}