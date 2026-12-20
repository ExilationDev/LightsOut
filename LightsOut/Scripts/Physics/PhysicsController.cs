using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Physics;

public abstract class PhysicsController
{
    public Body Body { get; set; }
    public Vector2 PixelPosition => PhysicsScale.ToDisplay(Body.Position);
    public Vector2 PixelVelocity => PhysicsScale.ToDisplay(Body.LinearVelocity);

    public virtual void Teleport(Vector2 target)
    {
        Body.Position = target;
        Body.LinearVelocity = Vector2.Zero;
    }

    public virtual void ApplyVelocity(Vector2 inputDirection, float speed)
    {
        Body.LinearVelocity = PhysicsScale.ToSim(inputDirection * speed);
    }
}
