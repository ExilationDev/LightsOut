using System;
using System.Collections.Generic;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Common;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;

namespace LightsOut.Scripts.Logic;

public sealed class PlayerAttackController : IDisposable
{
    public bool IsAttacking => _activeTimer > 0f;
    public bool CanAttack => _cooldownTimer <= 0f && !IsAttacking;
    public float AimAngle { get; private set; }
    public Vector2 AimDirection { get; private set; } = Vector2.UnitX;

    public event Action<Fixture, Vector2>? HitEnemy;

    private readonly Body _body;
    private readonly Fixture _hitbox;
    private readonly Queue<Fixture> _pendingHits = new();
    private readonly HashSet<Body> _hitThisSwing = new();

    private readonly float _activeDuration;
    private readonly float _cooldownDuration;
    private float _activeTimer;
    private float _cooldownTimer;
    private bool _disposed;

    public PlayerAttackController(
        World world,
        float rangePixels = 32f,
        float arcDegrees = 100f,
        int arcSegments = 5,
        float activeDuration = 0.12f,
        float cooldownDuration = 0.22f)
    {
        _activeDuration = activeDuration;
        _cooldownDuration = cooldownDuration;

        _body = world.CreateBody(Vector2.Zero, 0f, BodyType.Dynamic);
        _body.IgnoreGravity = true;
        _body.FixedRotation = false;
        _body.SleepingAllowed = false;
        _body.Enabled = false;

        Vertices arc = CreateArcVertices(PhysicsScale.ToSim(rangePixels), arcDegrees, arcSegments);
        _hitbox = _body.CreatePolygon(arc, 1f);

        _hitbox.IsSensor = true;
        _hitbox.Tag = "PlayerAttack";
        _hitbox.OnCollision += OnCollision;
    }

    public bool TryAttack(Vector2 originPixelPos, Vector2 targetPixelPos)
    {
        if (!CanAttack)
            return false;

        Vector2 dir = targetPixelPos - originPixelPos;
        if (dir.LengthSquared() <= 1e-6f)
            dir = AimDirection;
        else
            dir.Normalize();

        AimDirection = dir;
        AimAngle = MathF.Atan2(dir.Y, dir.X);

        _hitThisSwing.Clear();
        _pendingHits.Clear();

        _body.SetTransform(PhysicsScale.ToSim(originPixelPos), AimAngle);
        _body.LinearVelocity = Vector2.Zero;
        _body.Enabled = true;

        _activeTimer = _activeDuration;
        _cooldownTimer = _activeDuration + _cooldownDuration;
        return true;
    }

    public void Update(Vector2 originPixelPos, float dt)
    {
        if (_cooldownTimer > 0f)
            _cooldownTimer = MathF.Max(0f, _cooldownTimer - dt);

        if (_activeTimer <= 0f)
            return;

        _activeTimer -= dt;
        if (_activeTimer <= 0f)
        {
            _activeTimer = 0f;
            _body.Enabled = false;
            return;
        }

        _body.SetTransform(PhysicsScale.ToSim(originPixelPos), AimAngle);
        _body.LinearVelocity = Vector2.Zero;
    }

    public void PostPhysicsUpdate()
    {
        while (_pendingHits.Count > 0)
        {
            Fixture enemyFixture = _pendingHits.Dequeue();
            if (enemyFixture.Body is null)
                continue;

            HitEnemy?.Invoke(enemyFixture, AimDirection);
        }
    }

    public void Cancel()
    {
        _activeTimer = 0f;
        _pendingHits.Clear();
        _hitThisSwing.Clear();
        _body.Enabled = false;
    }

    private bool OnCollision(Fixture sender, Fixture other, Contact contact)
    {
        if (other.Tag is DungeonTile.Void or "Player")
            return false;

        if (!IsEnemyFixture(other))
            return false;

        if (other.Body is not null && _hitThisSwing.Add(other.Body))
            _pendingHits.Enqueue(other);

        return true;
    }

    private static bool IsEnemyFixture(Fixture other) =>
        other.Tag is "Enemy" || other.Body?.Tag is "Enemy";

    private static Vertices CreateArcVertices(float radiusSim, float arcDegrees, int segments)
    {
        int clampedSegments = Math.Clamp(segments, 2, 6);
        float halfRad = MathHelper.ToRadians(Math.Clamp(arcDegrees, 10f, 170f)) * 0.5f;

        var vertices = new Vertices(clampedSegments + 2) { Vector2.Zero };
        for (int i = 0; i <= clampedSegments; i++)
        {
            float t = (float)i / clampedSegments;
            float angle = MathHelper.Lerp(-halfRad, halfRad, t);
            vertices.Add(new Vector2(MathF.Cos(angle) * radiusSim, MathF.Sin(angle) * radiusSim));
        }
        return vertices;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _hitbox.OnCollision -= OnCollision;
        _pendingHits.Clear();
        _hitThisSwing.Clear();
    }
}
