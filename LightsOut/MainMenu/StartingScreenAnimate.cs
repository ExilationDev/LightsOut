using System;
using Gum.Wireframe;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens.Art_menu;

/// <summary>Plays the animated background: moves through the frames that sit side by side in one picture.</summary>
public class StartingScreenAnimation
{
    private readonly GraphicalUiElement _background;
    private readonly int _frameWidth;
    private readonly int _frameCount;
    private readonly float _frameSeconds;
    private float _elapsed;
    private int _frame;

    public StartingScreenAnimation(GraphicalUiElement background, int sheetWidth, int frameWidth, float frameSeconds)
    {
        _background = background;
        _frameWidth = frameWidth;
        _frameCount = Math.Max(1, sheetWidth / frameWidth);
        _frameSeconds = frameSeconds;
        _background.TextureLeft = 0;
    }

    public void Update(GameTime gameTime)
    {
        if (_frameCount <= 1 || _frameSeconds <= 0) return;

        _elapsed += (float)gameTime.ElapsedGameTime.TotalSeconds;
        while (_elapsed >= _frameSeconds)
        {
            _elapsed -= _frameSeconds;
            _frame = (_frame + 1) % _frameCount;
            _background.TextureLeft = _frame * _frameWidth;
        }
    }
}
