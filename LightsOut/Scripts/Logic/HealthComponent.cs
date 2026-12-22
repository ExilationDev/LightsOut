using System;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Logic;

[Obsolete]
public class HealthComponent
{
    public int MaxHealth { get; }
    public int CurrentHealth { get; private set; }
    public float DefaultInvulnerabilityDuration { get; }

    private float invulnerabilityTimer;

    public bool IsInvulnerable { get { return invulnerabilityTimer > 0; } }
    public bool IsDead { get { return CurrentHealth <= 0; } }
    public float InvulnerabilityRemaining { get { return invulnerabilityTimer; } }

    public event Action<int, int>? HealthChanged;
    public event Action<DamageInfo>? IsDamaged;
    public Action? Died;

    public HealthComponent(int maxHealth, float defaultInvulnerabilityDuration)
    {
        MaxHealth = Math.Max(1, maxHealth); // should not be 0
        CurrentHealth = maxHealth;
        DefaultInvulnerabilityDuration = Math.Max(0f, defaultInvulnerabilityDuration);
    }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (invulnerabilityTimer > 0f) invulnerabilityTimer = Math.Max(0f, invulnerabilityTimer - dt);
    }

    public bool TryTakeDamage(DamageInfo info)
    {
        if (IsDead || IsInvulnerable || info.Amount <= 0)
            return false;

        CurrentHealth = Math.Max(0, CurrentHealth - info.Amount);

        float iFrameDuration = info.InvulnerabilityOverride > 0f
            ? info.InvulnerabilityOverride
            : DefaultInvulnerabilityDuration;
        invulnerabilityTimer = iFrameDuration;

        if (HealthChanged != null) HealthChanged(CurrentHealth, MaxHealth);
        if (IsDamaged != null) IsDamaged(info);

        if (IsDead)
            if (Died != null) Died();

        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        int next = Math.Min(MaxHealth, CurrentHealth + amount);
        if (next == CurrentHealth) return;

        CurrentHealth = next;
        if (HealthChanged != null) HealthChanged(CurrentHealth, MaxHealth);
    }
}