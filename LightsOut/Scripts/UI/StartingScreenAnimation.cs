using System;
using Gum.Wireframe;
using Microsoft.Xna.Framework;

namespace LightsOut;

// Advances the Gum background through the horizontal frames in its texture sheet.
internal sealed class StartingScreenAnimation
{
    private readonly GraphicalUiElement background;
    private readonly int frameWidth;
    private readonly int frameCount;
    private readonly float frameSeconds;
    private float elapsedSeconds;
    private int frameIndex;

    public StartingScreenAnimation(
        GraphicalUiElement background,
        int sheetWidth,
        int frameWidth,
        float frameSeconds)
    {
        this.background = background;
        this.frameWidth = frameWidth;
        this.frameCount = Math.Max(1, sheetWidth / frameWidth);
        this.frameSeconds = frameSeconds;
        background.TextureLeft = 0;
    }

    public void Update(GameTime gameTime)
    {
        if (frameCount <= 1 || frameSeconds <= 0) return;

        elapsedSeconds += (float)gameTime.ElapsedGameTime.TotalSeconds;
        while (elapsedSeconds >= frameSeconds)
        {
            elapsedSeconds -= frameSeconds;
            frameIndex = (frameIndex + 1) % frameCount;
            background.TextureLeft = frameIndex * frameWidth;
        }
    }
}
