using LightsOut.Scripts.Entities;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;

namespace LightsOut.Scripts.Physics;

public sealed class EnemyPhysicsController : PhysicsController
{
    public EnemyPhysicsController(World world, Vector2 spawnWorldPos, int tileSize = 16, float radius = 0.375f, Vector2? colliderOffsetPixels = null)
    {
        Body = world.CreateBody(spawnWorldPos, 0f, BodyType.Dynamic);
        Body.IgnoreGravity = true;
        Body.FixedRotation = true;
        Body.LinearDamping = 0f;

        Vector2 offsetSim = PhysicsScale.ToSim(colliderOffsetPixels ?? Vector2.Zero);

        Fixture fixture = Body.CreateCircle(PhysicsScale.ToSim(radius * tileSize), 1f, offsetSim);
        fixture.Friction = 0f;
        fixture.Restitution = 0f;
        fixture.Tag = "Enemy";

        fixture.OnCollision += OnCollision;
    }

    public void SetEntityData(EntityData data) => Body.Tag = data;

    private bool OnCollision(Fixture sender, Fixture other, Contact contact)
    {
        if (other.Tag is DungeonTile.Void)
        {
            // TODO: Handle stuff here
        }
        return true;
    }
}
