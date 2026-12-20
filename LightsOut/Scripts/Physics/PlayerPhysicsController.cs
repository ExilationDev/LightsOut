using System;
using System.Collections.Generic;
using LightsOut.Scripts.Logic;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;

namespace LightsOut.Scripts.Physics;

public sealed class PlayerPhysicsController : PhysicsController, IDisposable
{
    public bool IsKnockedBack => knockbackTimer > 0f;
    public Vector2 ColliderCenterPixels => PixelPosition + colliderOffsetPixels;

    private readonly Fixture collider;
    private readonly Vector2 colliderOffsetPixels;

    private readonly Queue<IDamageSource> incomingContacts = new Queue<IDamageSource>();
    private readonly Dictionary<IDamageSource, int> activeHazardCounts = new Dictionary<IDamageSource, int>();
    private readonly List<IDamageSource> activeHazardSnapshot = new List<IDamageSource>();

    private Vector2 knockbackInitialVelocityPixels;
    private float knockbackTimer;
    private float knockbackDuration;
    private Vector2 lastFacingDirection = Vector2.UnitY;
    private bool disposed;

    public PlayerPhysicsController(World world, Vector2 spawnWorldPos, int tileSize = 16, float radius = 0.375f, Vector2? colliderOffsetPixels = null)
    {
        Body = world.CreateBody(spawnWorldPos, 0f, BodyType.Dynamic);
        Body.IgnoreGravity = true;
        Body.FixedRotation = true;
        Body.LinearDamping = 0f;
        Body.IsBullet = true;

        Vector2 offsetSim = PhysicsScale.ToSim(colliderOffsetPixels ?? Vector2.Zero);

        Fixture fixture = Body.CreateCircle(PhysicsScale.ToSim(radius * tileSize), 1f, offsetSim);
        fixture.Friction = 0f;
        fixture.Restitution = 0f;
        fixture.Tag = "Player";

        fixture.OnCollision += OnCollision;
    }
    private bool OnCollision(Fixture sender, Fixture other, Contact contact)
    {
        if (other.Tag is DungeonTile.Void)
        {
            // TODO: Handle stuff here
        }
        return true;
    }

    public void Dispose()
    {
        throw new NotImplementedException();
    }
}
