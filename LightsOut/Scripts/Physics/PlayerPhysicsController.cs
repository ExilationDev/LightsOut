using System.Diagnostics;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;

namespace LightsOut.Scripts.Physics;

public class PlayerPhysicsController
{
    public Body body { get; }
    public Vector2 PixelPosition => PhysicsScale.ToDisplay(body.Position);
    public Vector2 PixelVelocity => PhysicsScale.ToDisplay(body.LinearVelocity);

    public PlayerPhysicsController(World world, Vector2 spawnWorldPos, float tileSize = 16f, float radius = 0.375f, Vector2? colliderOffsetPixels = null)
    {
        body = world.CreateBody(spawnWorldPos, 0f, BodyType.Dynamic);
        body.IgnoreGravity = true;
        body.FixedRotation = true;
        body.LinearDamping = 0f;

        Vector2 offsetSim = PhysicsScale.ToSim(colliderOffsetPixels ?? Vector2.Zero);

        Fixture fixture = body.CreateCircle(PhysicsScale.ToSim(radius * tileSize), 1f, offsetSim);
        fixture.Friction = 0f;
        fixture.Restitution = 0f;
        fixture.Tag = "Player";

        fixture.OnCollision += OnCollision;
    }

    public void ApplyVelocity(Vector2 inputDirection, float speed)
    {
        body.LinearVelocity = PhysicsScale.ToSim(inputDirection * speed);
    }

    public void Teleport(Vector2 target)
    {
        body.Position = target;
        body.LinearVelocity = Vector2.Zero;
    }

    private bool OnCollision(Fixture sender, Fixture other, Contact contact)
    {
        if (other.Tag is DungeonTile.Void)
        {
            // TODO: Handle stuff here
        }
        return true;
    }
}
