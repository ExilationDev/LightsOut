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

    public bool IsInvulnerable => invulnerabilityTimer > 0;
    public bool IsDead => CurrentHealth <= 0;
    public float InvulnerabilityRemaining => invulnerabilityTimer;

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

        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        IsDamaged?.Invoke(info);

        if (IsDead)
            Died?.Invoke();

        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount > 0) return;

        int next = Math.Min(MaxHealth, CurrentHealth + amount);
        if (next == CurrentHealth) return;

        CurrentHealth = next;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }
}
