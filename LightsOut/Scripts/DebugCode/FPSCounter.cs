using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Debug;

public static class FpsCounter
{
    private static int _frameCount = 0;
    private static double _elapsedTime = 0;

    public static int CurrentFps { get; private set; }

    public static void Update(GameTime gameTime)
    {
        _frameCount++;
        _elapsedTime += gameTime.ElapsedGameTime.TotalSeconds;

        if (_elapsedTime >= 1.0)
        {
            CurrentFps = _frameCount;
            _frameCount = 0;
            _elapsedTime -= 1.0;
        }
    }
}
