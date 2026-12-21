using System;
using System.Collections.Generic;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;

namespace LightsOut.Scripts.Physics;

public sealed class PlayerPhysicsController : PhysicsController, IDisposable
{
    public bool IsInvulnerable => invulnerabilityTimer > 0f;

    public event Action<Fixture>? EnemyDamagedPlayer;
    public Vector2 ColliderCenterPixels => PixelPosition + colliderOffsetPixels;

    private readonly Fixture collider;
    private readonly Vector2 colliderOffsetPixels;
    private readonly Vector2 colliderOffsetSim;
    private readonly HashSet<Fixture> touchingEnemies = new HashSet<Fixture>();

    private Fixture? pendingHit;
    private Vector2 lastMoveDirection = Vector2.UnitY;
    private float invulnerabilityTimer;

    private readonly float knockbackSpeedPx;
    private readonly float invulnerabilityDuration;

    public PlayerPhysicsController(
        World world,
        Vector2 spawnWorldPos,
        int tileSize = 16,
        float radius = 0.375f,
        Vector2? colliderOffsetPixels = null,
        float knockbackSpeedPx = 220f,
        float invulnerabilityDuration = 1f
    ) {
        this.knockbackSpeedPx = knockbackSpeedPx;
        this.invulnerabilityDuration = invulnerabilityDuration;

        Body = world.CreateBody(spawnWorldPos, 0f, BodyType.Dynamic);
        Body.IgnoreGravity = true;
        Body.FixedRotation = true;
        Body.LinearDamping = 0f;
        Body.IsBullet = true;

        colliderOffsetSim = PhysicsScale.ToSim(colliderOffsetPixels ?? Vector2.Zero);

        collider = Body.CreateCircle(PhysicsScale.ToSim(radius * tileSize), 1f, colliderOffsetSim);
        collider.Friction = 0f;
        collider.Restitution = 0f;
        collider.Tag = "Player";

        collider.OnCollision += OnCollision;
        collider.OnSeparation += OnSeparation;
    }

    public override void ApplyVelocity(Vector2 inputDirection, float speed)
    {
        if (inputDirection.LengthSquared() > 0.0001f) lastMoveDirection = Vector2.Normalize(inputDirection);
        base.ApplyVelocity(inputDirection, speed);
    }

    public override void Teleport(Vector2 target)
    {
        pendingHit = null;
        touchingEnemies.Clear();
        base.Teleport(target);
    }

    public void Update(GameTime gameTime)
    {
        UpdatePush(gameTime);

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (invulnerabilityTimer > 0f)
        {
            invulnerabilityTimer = Math.Max(0f, invulnerabilityTimer - dt);
            pendingHit = null;
            return;
        }

        Fixture? hitter = pendingHit;
        pendingHit = null;

        if (hitter is null && touchingEnemies.Count > 0)
        {
            foreach (Fixture enemy in touchingEnemies)
            {
                hitter = enemy;
                break;
            }
        }

        if (hitter?.Body is null) return;

        Vector2 playerCenter = Body.Position + colliderOffsetSim;
        Vector2 pushDir = playerCenter - hitter.Body.Position;
        if (pushDir.LengthSquared() <= 0.0001f) pushDir = -lastMoveDirection;
        Push(pushDir, knockbackSpeedPx);
        invulnerabilityTimer = invulnerabilityDuration;

        EnemyDamagedPlayer?.Invoke(hitter);
    }

    private bool OnCollision(Fixture sender, Fixture other, Contact contact)
    {
        if (other.Tag is DungeonTile.Void)
        {
            // TODO: Handle stuff here
            return true;
        }

        if (IsEnemyFixture(other))
        {
            touchingEnemies.Add(other);
            pendingHit ??= other;
        }

        return true;
    }

    private void OnSeparation(Fixture sender, Fixture other, Contact contact)
    {
        if (IsEnemyFixture(other)) touchingEnemies.Remove(other);
    }

    private bool IsEnemyFixture(Fixture other) => other.Tag is "Enemy" || other.Body?.Tag is "Enemy";

    public void Dispose()
    {
        collider.OnCollision -= OnCollision;
        collider.OnSeparation -= OnSeparation;
        touchingEnemies.Clear();
        pendingHit = null;
    }
}
