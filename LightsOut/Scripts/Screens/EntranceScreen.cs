using System;
using Gum;
using LightsOut.MenuSupport;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameGum.GueDeriving;
using RenderingLibrary;

namespace LightsOut.Scripts.Screens;

// The first screen of the game: "LIGHTS OUT" lights up one letter at a time.
// Call Show() once, Update() every frame, and Hide() when leaving.
public class EntranceScreen
{
    private const int DesignWidth = 320;
    private const int DesignHeight = 180;
    private const int BarX = 100;
    private const int BarY = 120;
    private const int BarWidth = 120;

    private ContainerRuntime _box;
    private ColoredRectangleRuntime _background;
    private ColoredRectangleRuntime _loadingBar;

    private EntranceTitle _title;
    private SkipButton _skipButton;

    private GraphicsDevice _device;
    private Action _whenFinished;
    private float _time;
    private float _oldZoom;
    private bool _isShown;

    public void Show(GraphicsDevice device, Action whenFinished)
    {
        _device = device;
        _whenFinished = whenFinished;
        _time = 0;

        if (_box == null)
        {
            Build();
        }

        _title.Reset();
        _skipButton.Reset();

        if (!_isShown)
        {
            _oldZoom = SystemManagers.Default.Renderer.Camera.Zoom;
            GumService.Default.Root.Children.Add(_background);
            GumService.Default.Root.Children.Add(_box);
            _isShown = true;
        }

        UpdateLayout();
    }

    public void Hide()
    {
        if (!_isShown)
        {
            return;
        }

        GumService.Default.Root.Children.Remove(_background);
        GumService.Default.Root.Children.Remove(_box);
        SetZoom(_oldZoom);
        _isShown = false;
    }

    public void Update(GameTime gameTime)
    {
        // _whenFinished is null after the screen has finished
        if (!_isShown || _whenFinished == null)
        {
            return;
        }

        // limit the step so a slow first frame does not skip the animation
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += Math.Min(elapsed, 0.05f);

        UpdateLayout();
        _title.Update(_time);

        float endTime = _title.GetEndTime();
        _loadingBar.Width = BarWidth * Math.Min(_time / endTime, 1f);

        bool skipped = _skipButton.WasPressed();
        if (_time >= endTime || skipped)
        {
            Finish();
        }
    }

    private void Build()
    {
        _background = new ColoredRectangleRuntime();
        _background.Color = Color.Black;

        _box = MenuUI.Box(0, 0, DesignWidth, DesignHeight);
        _title = new EntranceTitle(_box, DesignWidth);
        _loadingBar = MenuUI.AddRect(_box, BarX, BarY, 0, 2, EntranceTitle.FlameColor);
        _skipButton = new SkipButton();
    }

    private void Finish()
    {
        Action action = _whenFinished;
        _whenFinished = null; // run it only once
        action();
    }

    // scales the screen to fit the window and keeps it centered
    private void UpdateLayout()
    {
        int scaleX = _device.Viewport.Width / DesignWidth;
        int scaleY = _device.Viewport.Height / DesignHeight;
        int scale = Math.Max(1, Math.Min(scaleX, scaleY));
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
        GumService.Default.CanvasWidth = _device.Viewport.Width / zoom;
        GumService.Default.CanvasHeight = _device.Viewport.Height / zoom;
        GumService.Default.Root.UpdateLayout();
    }
}
