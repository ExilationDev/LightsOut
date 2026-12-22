using System;
using System.IO;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LightsOut.Scripts.Screens.Art_menu;

// Animates the menu background. The frames are side by side in one PNG.
// If the PNG is missing, Gum's still picture stays.
public class BackgroundAnimation
{
    private readonly GraphicalUiElement _stillPicture;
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

        LoadSheet(device, sheetPaths);
    }

    // call every frame
    public void Update(float seconds)
    {
        if (_sheet == null || _frameCount <= 1 || _frameSeconds <= 0)
        {
            return;
        }

        float loopSeconds = _frameSeconds * _frameCount;
        _time = (_time + seconds) % loopSeconds;
        _frame = Math.Min((int)(_time / _frameSeconds), _frameCount - 1);
    }

    // call before drawing Gum so the signs and buttons are on top
    public void Draw(SpriteBatch batch, int scale, Rectangle wholePicture)
    {
        DrawFrame(batch, GetTargetArea(scale, wholePicture));
    }

    // for the popups: always fills the whole picture, no need for the gum layout
    public void DrawFull(SpriteBatch batch, Rectangle wholePicture)
    {
        DrawFrame(batch, wholePicture);
    }

    private void DrawFrame(SpriteBatch batch, Rectangle target)
    {
        if (_sheet == null)
        {
            return;
        }

        Rectangle source = new Rectangle(_frame * _frameWidth, 0, _frameWidth, _sheet.Height);

        batch.Begin(blendState: BlendState.NonPremultiplied, samplerState: SamplerState.PointClamp);
        batch.Draw(_sheet, target, source, Color.White);
        batch.End();
    }

    private void LoadSheet(GraphicsDevice device, string[] sheetPaths)
    {
        string path = FindFirstExistingFile(sheetPaths);

        if (path == null)
        {
            PrintMissingSheet(sheetPaths);
            return;
        }

        using (FileStream stream = File.OpenRead(path))
        {
            _sheet = Texture2D.FromStream(device, stream);
        }

        _frameCount = Math.Max(1, _sheet.Width / _frameWidth);

        if (_stillPicture != null)
        {
            _stillPicture.Visible = false;
        }

        Console.WriteLine($"[BackgroundAnimation] playing {_frameCount} frames from {path}");
    }

    private string FindFirstExistingFile(string[] paths)
    {
        foreach (string path in paths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private void PrintMissingSheet(string[] triedPaths)
    {
        Console.WriteLine("[BackgroundAnimation] starting_screen_sheet.png not found, background stays still. Looked in:");

        foreach (string path in triedPaths)
        {
            Console.WriteLine("    " + path);
        }
    }

    // the frame goes where the still picture was
    private Rectangle GetTargetArea(int scale, Rectangle wholePicture)
    {
        if (_stillPicture == null)
        {
            return wholePicture;
        }

        float width = _stillPicture.AbsoluteRight - _stillPicture.AbsoluteLeft;
        float height = _stillPicture.AbsoluteBottom - _stillPicture.AbsoluteTop;

        if (width <= 0 || height <= 0)
        {
            return wholePicture;
        }

        return new Rectangle(
            (int)MathF.Round(_stillPicture.AbsoluteLeft * scale),
            (int)MathF.Round(_stillPicture.AbsoluteTop * scale),
            (int)MathF.Round(width * scale),
            (int)MathF.Round(height * scale));
    }
}