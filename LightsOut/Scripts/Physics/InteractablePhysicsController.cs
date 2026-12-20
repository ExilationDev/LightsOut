using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Physics;

// ahh yes, even the interactables have a physics controller of their own
public sealed class InteractablePhysicsController : PhysicsController
{
    public InteractablePhysicsController(World world, Vector2 spawnWorldPos, int tileSize = 16, float radius = 0.4f, Vector2? colliderOffsetPixels = null)
    {
        Body = world.CreateBody(spawnWorldPos, 0f, BodyType.Static);
        Body.IgnoreGravity = true;
        Body.FixedRotation = true;
        Body.LinearDamping = 0f;

        Vector2 offsetSim = PhysicsScale.ToSim(colliderOffsetPixels ?? Vector2.Zero);

        Fixture fixture = Body.CreateCircle(PhysicsScale.ToSim(radius * tileSize), 1f, offsetSim);
        fixture.Friction = 0f;
        fixture.Restitution = 0f;
        fixture.Tag = "Interactable";
    }
}
