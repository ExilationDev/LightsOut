using System;
using System.Collections.Generic;
using Gum;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;
using RenderingLibrary;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens;

// loading screen before the game starts: black bg, title, loading bar, random tip
// click the tip (or press Space) to see the next one
// Show() it and call Update() every frame. It runs the loading steps one per frame (so the bar keeps moving),
// and when the work is done and the bar is full it runs the action once. Call Hide() after the game loaded
public class LoadingScreen
{
    private const int DesignWidth = 320, DesignHeight = 180; // laid out at this size then zoomed to fit
    private const int BarX = 60, BarY = 86, BarWidth = 200;
    private const float MinSeconds = 1f;                    // shortest time it stays up

    private static readonly string[] Tips =
    {
        "Stay close to the light.",
        "Not every shadow is empty.",
        "Listen. The cave talks back.",
        "Dark corners hide secrets.",
        "Keep your light on.",
    };

    private readonly Random _random = new Random();

    private ContainerRuntime _box;
    private ColoredRectangleRuntime _background, _fill;
    private TextRuntime _status, _tip;
    private GraphicsDevice _device;
    private Action _then;
    private IEnumerator<float> _work;   // the real loading, one step per frame
    private float _realProgress;
    private float _time, _oldZoom;
    private int _fullFrames, _scale, _tipIndex;
    private bool _wasClicking;
    private KeyboardState _prevKeys;
    private bool _shown;

    private GumService GumUI => GumService.Default;

    // ------------------------------------------------------------ build
    private void Build()
    {
        _background = new ColoredRectangleRuntime { Color = Color.Black };
        _box = MenuUI.Box(0, 0, DesignWidth, DesignHeight);

        CenteredText("LIGHTS OUT", 48);

        // loading bar: border, empty part, filled part
        MenuUI.AddRect(_box, BarX - 1, BarY - 1, BarWidth + 2, 8, new Color(200, 200, 200));
        MenuUI.AddRect(_box, BarX, BarY, BarWidth, 6, Color.Black);
        _fill = MenuUI.AddRect(_box, BarX, BarY, 0, 6, Color.White);

        _status = CenteredText("Loading", 100);
        _tip = CenteredText("", 128);
        _tip.Color = new Color(140, 140, 140);
    }

    // text centered across the whole design width
    private TextRuntime CenteredText(string text, int y)
    {
        TextRuntime line = MenuUI.AddText(_box, text, 0, y);
        line.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
        line.Width = DesignWidth;
        line.HorizontalAlignment = HorizontalAlignment.Center;
        return line;
    }

    // ------------------------------------------------------------ show / hide
    // then = runs once when the loading is done and the bar is full
    public void Show(GraphicsDevice device, Action then)
    {
        Show(device, null, then);
    }

    // work = the heavy loading as small steps, each yield is the progress 0..1 (null = nothing to load)
    public void Show(GraphicsDevice device, IEnumerable<float> work, Action then)
    {
        _device = device;
        _then = then;
        _work = work?.GetEnumerator();
        _realProgress = work == null ? 1f : 0f;
        _time = 0;
        _fullFrames = 0;

        if (_box == null) Build();

        if (!_shown)
        {
            _oldZoom = SystemManagers.Default.Renderer.Camera.Zoom;
            GumUI.Root.Children.Add(_background);
            GumUI.Root.Children.Add(_box);
            _shown = true;
        }

        _tipIndex = _random.Next(Tips.Length);
        _tip.Text = Tips[_tipIndex];
        _prevKeys = Keyboard.GetState();
        _wasClicking = true; // a click that's still held from before doesn't count
        Layout();
    }

    public void Hide()
    {
        if (!_shown) return;
        _shown = false;

        GumUI.Root.Children.Remove(_background);
        GumUI.Root.Children.Remove(_box);
        Mouse.SetCursor(MouseCursor.Arrow);
        SetZoom(_oldZoom);
    }

    // ------------------------------------------------------------ every frame
    public void Update(GameTime gameTime)
    {
        if (!_shown) return;

        _time += (float)gameTime.ElapsedGameTime.TotalSeconds;
        Layout();

        // one loading step per frame, the bar is drawn between steps
        if (_work != null)
        {
            if (_work.MoveNext()) _realProgress = _work.Current;
            else
            {
                _work = null;
                _realProgress = 1f;
            }
        }

        float progress = Math.Min(_realProgress, Math.Min(_time / MinSeconds, 1f));
        _fill.Width = BarWidth * progress;
        _status.Text = "Loading" + new string('.', (int)(_time * 3) % 4);
        UpdateTip();

        if (progress < 1f || _work != null || _then == null) return;
        if (++_fullFrames < 2) return; // let the full bar draw first

        Action done = _then;
        _then = null; // only run once
        done();
    }

    // click the tip (or Space) = next tip, hand cursor when hovering it
    private void UpdateTip()
    {
        MouseState mouse = Mouse.GetState();
        KeyboardState keys = Keyboard.GetState();

        // mouse position in design coordinates
        float x = mouse.X / (float)_scale - _box.X;
        float y = mouse.Y / (float)_scale - _box.Y;
        bool overTip = x >= 40 && x <= DesignWidth - 40 && y >= 124 && y <= 142;
        Mouse.SetCursor(overTip ? MouseCursor.Hand : MouseCursor.Arrow);

        bool clicking = mouse.LeftButton == ButtonState.Pressed;
        bool clicked = overTip && clicking && !_wasClicking;
        bool space = keys.IsKeyDown(Keys.Space) && _prevKeys.IsKeyUp(Keys.Space);
        _wasClicking = clicking;
        _prevKeys = keys;

        if (!clicked && !space) return;

        _tipIndex = (_tipIndex + 1) % Tips.Length;
        _tip.Text = Tips[_tipIndex];
        MenuButton.PlayTick();
    }

    // whole number zoom that fits, picture in the middle, black bg everywhere
    private void Layout()
    {
        int scale = Math.Max(1, Math.Min(_device.Viewport.Width / DesignWidth, _device.Viewport.Height / DesignHeight));
        _scale = scale;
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