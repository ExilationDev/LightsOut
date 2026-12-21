using System;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using static Mysqlx.Crud.Order.Types;

namespace LightsOut.Scripts.Physics;

public abstract class PhysicsController
{
    public Body Body { get; set; }
    public Vector2 PixelPosition => PhysicsScale.ToDisplay(Body.Position);
    public Vector2 PixelVelocity => PhysicsScale.ToDisplay(Body.LinearVelocity);

    private Vector2 pushVelocity;

    public virtual void Teleport(Vector2 target)
    {
        Body.Position = target;
        Body.LinearVelocity = Vector2.Zero;
        pushVelocity = Vector2.Zero;
    }

    public virtual void ApplyVelocity(Vector2 inputDirection, float speed)
    {
        Body.LinearVelocity = PhysicsScale.ToSim(inputDirection * speed + pushVelocity);
    }

    public virtual void Push(Vector2 direction, float speed)
    {
        if (direction.LengthSquared() <= 0.0001f) return;

        direction.Normalize();
        pushVelocity = direction * speed;
    }

    public virtual void UpdatePush(GameTime gameTime, float drag = 10f)
    {
        if (pushVelocity == Vector2.Zero) return;
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        pushVelocity *= MathF.Exp(-drag * dt);

        if (pushVelocity.LengthSquared() < 1f) pushVelocity = Vector2.Zero;
    }
}
