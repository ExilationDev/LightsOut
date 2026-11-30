using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

// References:
// [MGANIM] MonoGame - Animating a Sprite:
// https://docs.monogame.net/articles/getting_to_know/howto/graphics/HowTo_Animate_Sprite.html
// [MGRT] MonoGame Community - Pixel Art Resolution Scaling:
// https://community.monogame.net/t/pixel-art-resolution-scaling/15272
// [CONTENT] MonoGame Community - Content.Load path:
// https://community.monogame.net/t/content-load-path/19828
// [C#] Microsoft coding conventions:
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

namespace LightsOut.Scripts.UI
{
    public class MainMenu
    {
        private readonly GameConfig config;
        private Texture2D backgroundStrip;
        private int currentFrame;
        private int frameCount;
        private float frameTimer;

        public MainMenu(GameConfig config)
        {
            this.config = config;
        }

        public void LoadContent(ContentManager content)
        {
            // [C#] Validate configuration at the content-loading boundary.
            if (config.Menu.BackgroundFrameSeconds <= 0)
            {
                throw new InvalidOperationException("Menu background frame time must be greater than zero.");
            }

            // [CONTENT][MGANIM] Load the cave sprite strip through the Content Pipeline.
            backgroundStrip = content.Load<Texture2D>(config.Menu.BackgroundPath);
            // [MGANIM] Derive the frame count from the strip width.
            frameCount = backgroundStrip.Width / config.Scene.Width;
            if (frameCount <= 0)
            {
                throw new InvalidDataException("Menu background strip has no complete frames.");
            }
        }

        public void UpdateBackground(GameTime gameTime)
        {
            // [MGANIM] ElapsedGameTime drives the frame timer.
            frameTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            // [MGANIM] Advance and loop through the strip frames.
            while (frameTimer >= config.Menu.BackgroundFrameSeconds)
            {
                frameTimer -= config.Menu.BackgroundFrameSeconds;
                currentFrame = (currentFrame + 1) % frameCount;
            }
        }

        public void DrawBackground(SpriteBatch spriteBatch)
        {
            // [MGANIM][MGRT] Draw the current frame at the scene's pixel size.
            // Reference pattern from MonoGame's "Animating a Sprite" tutorial.
            spriteBatch.Draw(
                backgroundStrip,
                new Rectangle(0, 0, config.Scene.Width, config.Scene.Height),
                new Rectangle(currentFrame * config.Scene.Width, 0, config.Scene.Width, config.Scene.Height),
                Color.White);
        }
    }
}
