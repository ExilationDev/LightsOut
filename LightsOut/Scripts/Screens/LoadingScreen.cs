using System;
using Gum;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameGum.GueDeriving;
using RenderingLibrary;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens;

// loading screen before the game: loading bar in the middle, "Loading..." above it and a random tip below
// Show() it, call Update() every frame, it runs the action once when the bar is full
// call Hide() after the game finished loading
public class LoadingScreen
{
    private const int DesignWidth = 320, DesignHeight = 180; // laid out at this size then zoomed
    private const int BarX = 60, BarY = 87, BarWidth = 200;   // bar sits in the middle of the screen
    private const float MinSeconds = 2.5f;                  // shortest time it stays up

    private static readonly string[] Tips =
    {
        "Stay close to the light.",
        "Not every shadow is empty.",
        "Listen. The cave talks back.",
        "Dark corners hide secrets.",
        "Keep your lantern lit.",
    };

    private readonly Random _random = new Random();

    private ContainerRuntime _box;
    private ColoredRectangleRuntime _background, _fill;
    private TextRuntime _status, _tip;
    private GraphicsDevice _device;
    private Action _then;
    private float _time, _oldZoom;
    private int _fullFrames;
    private bool _shown;

    private GumService GumUI => GumService.Default;

    // makes all the shapes and texts once
    private void Build()
    {
        _background = new ColoredRectangleRuntime { Color = new Color(4, 8, 16) };
        _box = MenuUI.Box(0, 0, DesignWidth, DesignHeight);

        // loading bar: border, empty part, filled part
        MenuUI.AddRect(_box, BarX - 1, BarY - 1, BarWidth + 2, 8, new Color(200, 200, 200));
        MenuUI.AddRect(_box, BarX, BarY, BarWidth, 6, Color.Black);
        _fill = MenuUI.AddRect(_box, BarX, BarY, 0, 6, Color.White);

        _status = CenteredText("Loading", BarY - 22);
        _tip = CenteredText("", BarY + 22);
        _tip.Color = new Color(140, 140, 140);
    }

    // text centered across the whole width
    private TextRuntime CenteredText(string text, int y)
    {
        TextRuntime line = MenuUI.AddText(_box, text, 0, y);
        line.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
        line.Width = DesignWidth;
        line.HorizontalAlignment = HorizontalAlignment.Center;
        return line;
    }

    // then = runs once when the bar is full
    public void Show(GraphicsDevice device, Action then)
    {
        _device = device;
        _then = then;
        _time = 0;
        _fullFrames = 0;

        if (_box == null) Build();

        if (!_shown)
        {
            _oldZoom = SystemManagers.Default.Renderer.Camera.Zoom; // save to restore later
            GumUI.Root.Children.Add(_background);
            GumUI.Root.Children.Add(_box);
            _shown = true;
        }

        _tip.Text = Tips[_random.Next(Tips.Length)];
        Layout();
    }

    public void Hide()
    {
        if (!_shown) return;
        _shown = false;

        GumUI.Root.Children.Remove(_background);
        GumUI.Root.Children.Remove(_box);
        SetZoom(_oldZoom);
    }

    public void Update(GameTime gameTime)
    {
        if (!_shown) return;

        _time += (float)gameTime.ElapsedGameTime.TotalSeconds;
        Layout();

        float progress = Math.Min(_time / MinSeconds, 1f);
        _fill.Width = BarWidth * progress;
        _status.Text = "Loading" + new string('.', (int)(_time * 3) % 4);

        if (progress < 1f || _then == null) return;
        if (++_fullFrames < 2) return; // wait so the full bar gets drawn first

        Action done = _then;
        _then = null; // only run once
        done();
    }

    // whole-number zoom to fit the window, picture centered, dark background everywhere
    private void Layout()
    {
        int scale = Math.Max(1, Math.Min(_device.Viewport.Width / DesignWidth, _device.Viewport.Height / DesignHeight));
        SetZoom(scale);

        float width = _device.Viewport.Width / (float)scale;
        float height = _device.Viewport.Height / (float)scale;

        _background.Width = width;
        _background.Height = height;
        _box.X = (width - DesignWidth) / 2;
        _box.Y = (height - DesignHeight) / 2;
    }

    private void SetZoom(float zoom)
    {
        SystemManagers.Default.Renderer.Camera.Zoom = zoom;
        GumUI.CanvasWidth = _device.Viewport.Width / zoom;
        GumUI.CanvasHeight = _device.Viewport.Height / zoom;
        GumUI.Root.UpdateLayout();
    }
}