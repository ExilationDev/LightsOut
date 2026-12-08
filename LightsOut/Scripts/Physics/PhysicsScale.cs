using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Physics;

public static class PhysicsScale
{
    public static float PixelsPerMeter { get; set; } = 16f;

    public static float ToSim(float displayUnits) => displayUnits / PixelsPerMeter;
    public static float ToDisplay(float simMeters) => simMeters * PixelsPerMeter;

    public static Vector2 ToSim(Vector2 displayPos) => displayPos / PixelsPerMeter;
    public static Vector2 ToDisplay(Vector2 simPos) => simPos * PixelsPerMeter;
}
