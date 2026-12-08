using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Common;
using nkast.Aether.Physics2D.Dynamics;
using System;

namespace LightsOut.Scripts.Physics;

public class PhysicsDebugRenderer : IDisposable
{
    private readonly Texture2D _pixel;

    public bool Enabled { get; set; } = true;
    public Color StaticColor { get; set; } = Color.LimeGreen;
    public Color DynamicColor { get; set; } = Color.Cyan;
    public Color SensorColor { get; set; } = Color.Yellow;

    public PhysicsDebugRenderer(GraphicsDevice graphicsDevice)
    {
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public void Draw(SpriteBatch spriteBatch, World world, float lineThickness = 0.03f)
    {
        if (!Enabled) return;

        foreach (Body body in world.BodyList)
        {
            if (!body.Enabled) continue;

            foreach (Fixture fixture in body.FixtureList)
            {
                Color color = fixture.IsSensor
                    ? SensorColor
                    : (body.BodyType == BodyType.Static ? StaticColor : DynamicColor);

                DrawFixture(spriteBatch, body, fixture, color, lineThickness);
            }
        }
    }

    private void DrawFixture(
        SpriteBatch spriteBatch,
        Body body,
        Fixture fixture,
        Color color,
        float thickness)
    {
        switch (fixture.Shape)
        {
            case PolygonShape poly:
                DrawPolygon(spriteBatch, body, poly.Vertices, color, thickness);
                break;

            case CircleShape circle:
                Vector2 worldCenter = PhysicsScale.ToDisplay(body.GetWorldPoint(circle.Position));
                float displayRadius = PhysicsScale.ToDisplay(circle.Radius);
                DrawCircle(spriteBatch, worldCenter, displayRadius, color, thickness);
                break;

            case EdgeShape edgeShape:
                DrawLine(
                    spriteBatch,
                    body.GetWorldPoint(edgeShape.Vertex1),
                    body.GetWorldPoint(edgeShape.Vertex2),
                    color,
                    thickness);
                break;

            case ChainShape chain:
                for (int i = 0; i < chain.Vertices.Count - 1; i++)
                {
                    DrawLine(
                        spriteBatch,
                        body.GetWorldPoint(chain.Vertices[i]),
                        body.GetWorldPoint(chain.Vertices[i + 1]),
                        color,
                        thickness);
                }
                break;
        }
    }

    private void DrawPolygon(SpriteBatch spriteBatch, Body body, Vertices vertices, Color color, float thickness)
    {
        int count = vertices.Count;
        for (int i = 0; i < count; i++)
        {
            Vector2 start = PhysicsScale.ToDisplay(body.GetWorldPoint(vertices[i]));
            Vector2 end = PhysicsScale.ToDisplay(body.GetWorldPoint(vertices[(i + 1) % count]));
            DrawLine(spriteBatch, start, end, color, thickness);
        }
    }

    private void DrawCircle(
        SpriteBatch spriteBatch,
        Vector2 center,
        float radius,
        Color color,
        float thickness,
        int segments = 24)
    {
        float step = MathHelper.TwoPi / segments;
        Vector2 prev = center + new Vector2(radius, 0f);

        for (int i = 1; i <= segments; i++)
        {
            float angle = i * step;
            Vector2 next = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            DrawLine(spriteBatch, prev, next, color, thickness);
            prev = next;
        }
    }

    private void DrawLine(
        SpriteBatch spriteBatch,
        Vector2 start,
        Vector2 end,
        Color color,
        float thickness)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length <= 0.0001f) return;

        float angle = MathF.Atan2(delta.Y, delta.X);

        spriteBatch.Draw(
            texture: _pixel,
            position: start,
            sourceRectangle: null,
            color: color,
            rotation: angle,
            origin: new Vector2(0f, 0.5f),
            scale: new Vector2(length, thickness),
            effects: SpriteEffects.None,
            layerDepth: 0f);
    }

    public void Dispose() => _pixel.Dispose();
}
