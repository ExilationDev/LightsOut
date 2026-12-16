using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Effects;

public static class DepthHelper
{
    private const float MaxWorldHeight = 100000f;

    private const float MinEntityDepth = 0.2f;
    private const float DepthRange = 0.6f;

    public static float GetYSortDepth(float feetY)
    {
        float normalizedY = MathHelper.Clamp(feetY / MaxWorldHeight, 0f, 1f);
        return MinEntityDepth + (normalizedY * DepthRange);
    }
}
