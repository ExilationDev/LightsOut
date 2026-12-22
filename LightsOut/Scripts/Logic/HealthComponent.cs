using System;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Logic;

// Keeps track of health and the short "can't be hit" time after a hit.
[Obsolete]
public class HealthComponent
{
    public int MaxHealth { get; }
    public int CurrentHealth { get; private set; }
    public float DefaultInvulnerabilityDuration { get; }

    private float _invulnerabilityTimer;

    public bool IsInvulnerable => _invulnerabilityTimer > 0f;
    public bool IsDead => CurrentHealth <= 0;
    public float InvulnerabilityRemaining => _invulnerabilityTimer;

    // Other classes (like the HP bar) subscribe to these.
    public event Action<int, int>? HealthChanged;
    public event Action<DamageInfo>? IsDamaged;
    public event Action? Died;

    public HealthComponent(int maxHealth, float defaultInvulnerabilityDuration)
    {
        MaxHealth = Math.Max(1, maxHealth);          // never 0
        CurrentHealth = MaxHealth;
        DefaultInvulnerabilityDuration = Math.Max(0f, defaultInvulnerabilityDuration);
    }

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _invulnerabilityTimer = Math.Max(0f, _invulnerabilityTimer - dt);
    }

    public bool TryTakeDamage(DamageInfo info)
    {
        if (IsDead || IsInvulnerable || info.Amount <= 0)
            return false;

        CurrentHealth = Math.Max(0, CurrentHealth - info.Amount);

        if (info.InvulnerabilityOverride > 0f)
            _invulnerabilityTimer = info.InvulnerabilityOverride;
        else
            _invulnerabilityTimer = DefaultInvulnerabilityDuration;

        if (HealthChanged != null) HealthChanged(CurrentHealth, MaxHealth);
        if (IsDamaged != null) IsDamaged(info);
        if (IsDead && Died != null) Died();

        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;   // fixed: it was "amount > 0", so healing never worked

        int next = Math.Min(MaxHealth, CurrentHealth + amount);
        if (next == CurrentHealth) return;

        CurrentHealth = next;
        if (HealthChanged != null) HealthChanged(CurrentHealth, MaxHealth);
    }
}