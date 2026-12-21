using System;
using System.Numerics;

namespace LightsOut.Scripts.Effects;

public sealed class CameraShake
{
    public Vector2 Offset { get; private set; }
    public bool IsShaking => trauma > 0f;

    private readonly float maxOffset;
    private readonly float decayRate;
    private readonly float sampleInterval;

    private float trauma;
    private float sampleTimer;

    public CameraShake(float maxOffset = 7f, float decayRate = 2.5f, float sampleInterval = 0.025f)
    {
        this.maxOffset = maxOffset;
        this.decayRate = decayRate;
        this.sampleInterval = sampleInterval;
    }

    public void AddTrauma(float amount)
    {
        trauma = MathF.Min(1f, trauma + amount);
        sampleTimer = 0f;
    }

    public void Update(float dt)
    {
        if (trauma <= 0f)
        {
            Offset = Vector2.Zero;
            return;
        }

        trauma = MathF.Max(0f, trauma - decayRate * dt);
        if (trauma <= 0f)
        {
            Offset = Vector2.Zero;
            return;
        }

        sampleTimer -= dt;
        if (sampleTimer <= 0f)
        {
            sampleTimer = sampleInterval;
            float intensity = trauma * trauma; // n^2 quadratic curve

            float x = (Random.Shared.NextSingle() * 2f - 1f) * maxOffset * intensity;
            float y = (Random.Shared.NextSingle() * 2f - 1f) * maxOffset * intensity;
            Offset = new Vector2(x, y);
        }
    }

    public void Reset()
    {
        trauma = 0f;
        sampleTimer = 0f;
        Offset = Vector2.Zero;
    }
}
