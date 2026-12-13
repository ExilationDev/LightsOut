using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Physics;

public class InteractablePhysicsController
{
    public Body body { get; }
    public Vector2 PixelPosition => PhysicsScale.ToDisplay(body.Position);
    public Vector2 PixelVelocity => PhysicsScale.ToDisplay(body.LinearVelocity);

    public InteractablePhysicsController(World world, Vector2 spawnWorldPos, float tileSize = 16f, float radius = 0.4f, Vector2? colliderOffsetPixels = null)
    {
        body = world.CreateBody(spawnWorldPos, 0f, BodyType.Static);
        body.IgnoreGravity = true;
        body.FixedRotation = true;
        body.LinearDamping = 0f;

        Vector2 offsetSim = PhysicsScale.ToSim(colliderOffsetPixels ?? Vector2.Zero);

        Fixture fixture = body.CreateCircle(PhysicsScale.ToSim(radius * tileSize), 1f, offsetSim);
        fixture.Friction = 0f;
        fixture.Restitution = 0f;
        fixture.Tag = "Interactable";
    }

    public void Teleport(Vector2 target)
    {
        body.Position = target;
        body.LinearVelocity = Vector2.Zero;
    }
}
