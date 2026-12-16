using System;
using System.IO;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LightsOut.Scripts.Screens.Art_menu;

// animates the starting screen background
// the frames are side by side in one PNG (made from starting_screen.aseprite)
// it draws the current frame itself, behind the Gum elements, and hides the still picture from Gum
// if the PNG is missing, Gum's still picture stays and the console says where it looked
public class BackgroundAnimation
{
    private readonly GraphicalUiElement _stillPicture; // the picture in the gum project, replaced by the animation
    private readonly int _frameWidth;
    private readonly float _frameSeconds;
    private Texture2D _sheet;
    private int _frameCount;
    private int _frame;
    private float _time;

    // sheetPaths = places to look for the PNG, the first one that exists is used
    public BackgroundAnimation(GraphicsDevice device, GraphicalUiElement stillPicture, int frameWidth, float frameSeconds, params string[] sheetPaths)
    {
        _stillPicture = stillPicture;
        _frameWidth = frameWidth;
        _frameSeconds = frameSeconds;

        string path = Array.Find(sheetPaths, File.Exists);
        if (path == null)
        {
            Console.WriteLine("[BackgroundAnimation] starting_screen_sheet.png not found, background stays still. Looked in:");
            foreach (string tried in sheetPaths) Console.WriteLine("    " + tried);
            return;
        }

        using (FileStream stream = File.OpenRead(path)) _sheet = Texture2D.FromStream(device, stream);
        _frameCount = Math.Max(1, _sheet.Width / frameWidth);

        if (_stillPicture != null) _stillPicture.Visible = false;
        Console.WriteLine($"[BackgroundAnimation] playing {_frameCount} frames from {path}");
    }

    // call every frame
    public void Update(float seconds)
    {
        if (_sheet == null || _frameCount <= 1 || _frameSeconds <= 0) return;

        _time = (_time + seconds) % (_frameSeconds * _frameCount);
        _frame = Math.Min((int)(_time / _frameSeconds), _frameCount - 1);
    }

    // draws the current frame where the still picture was (scale = zoom of the picture being drawn into)
    // call it before drawing Gum so the signs and buttons are on top
    public void Draw(SpriteBatch batch, int scale, Rectangle wholePicture)
    {
        if (_sheet == null) return;

        Rectangle target = wholePicture;
        if (_stillPicture != null)
        {
            float width = _stillPicture.AbsoluteRight - _stillPicture.AbsoluteLeft;
            float height = _stillPicture.AbsoluteBottom - _stillPicture.AbsoluteTop;
            if (width > 0 && height > 0)
            {
                target = new Rectangle(
                    (int)MathF.Round(_stillPicture.AbsoluteLeft * scale),
                    (int)MathF.Round(_stillPicture.AbsoluteTop * scale),
                    (int)MathF.Round(width * scale),
                    (int)MathF.Round(height * scale));
            }
        }

        Rectangle source = new Rectangle(_frame * _frameWidth, 0, _frameWidth, _sheet.Height);

        batch.Begin(blendState: BlendState.NonPremultiplied, samplerState: SamplerState.PointClamp);
        batch.Draw(_sheet, target, source, Color.White);
        batch.End();
    }
}