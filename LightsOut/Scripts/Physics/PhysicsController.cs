using System;
using System.Collections.Generic;
using System.Linq;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;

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
