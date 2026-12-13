using System;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XnaInput = Microsoft.Xna.Framework.Input;

namespace LightsOut.Scripts;

// Window size and borderless fullscreen (F11, Alt+Enter, or the maximize button).
public class WindowController
{
    // Ask SDL if the window was maximized (MonoGame can't tell)
    [DllImport("SDL2", EntryPoint = "SDL_GetWindowFlags")] private static extern uint SDL_GetWindowFlags(IntPtr window);
    [DllImport("SDL2", EntryPoint = "SDL_RestoreWindow")] private static extern void SDL_RestoreWindow(IntPtr window);
    private const uint SDL_WINDOW_MAXIMIZED = 0x80;

    private readonly Game _game;
    private readonly GraphicsDeviceManager _graphics;

    private bool _borderless;
    private bool _wasMaximized;
    private float _toggleLockout;   // ignore window changes briefly after toggling
    private Point _windowedSize;
    private XnaInput.KeyboardState _prevKeys;

    public WindowController(Game game, GraphicsDeviceManager graphics)
    {
        _game = game;
        _graphics = graphics;
    }

    public void Start(int w, int h)
    {
        _windowedSize = FitToScreen(w, h);
        _graphics.PreferredBackBufferWidth = _windowedSize.X;
        _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        _graphics.ApplyChanges();
    }

    public void Update(GameTime gameTime)
    {
        XnaInput.KeyboardState keys = XnaInput.Keyboard.GetState();
        bool alt = keys.IsKeyDown(XnaInput.Keys.LeftAlt) || keys.IsKeyDown(XnaInput.Keys.RightAlt);
        bool toggleKey = (keys.IsKeyDown(XnaInput.Keys.F11) && _prevKeys.IsKeyUp(XnaInput.Keys.F11))
                      || (alt && keys.IsKeyDown(XnaInput.Keys.Enter) && _prevKeys.IsKeyUp(XnaInput.Keys.Enter));
        _prevKeys = keys;

        bool maximized = false;
        try { maximized = (SDL_GetWindowFlags(_game.Window.Handle) & SDL_WINDOW_MAXIMIZED) != 0; }
        catch (Exception) { }

        _toggleLockout -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        bool maximizeClicked = maximized && !_wasMaximized && _toggleLockout <= 0f && !_borderless;
        _wasMaximized = maximized;

        if (toggleKey || maximizeClicked) SetBorderless(!_borderless);
        else if (!_borderless && _toggleLockout <= 0f) FollowWindowSize();
    }

    // Biggest size that fits the screen with room for title bar and taskbar
    private static Point FitToScreen(int w, int h)
    {
        DisplayMode d = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        return new Point(Math.Min(w, d.Width - 40), Math.Min(h, d.Height - 130));
    }

    // Borderless = no title bar, top-left, full monitor size
    private void SetBorderless(bool on)
    {
        DisplayMode d = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;

        if (on)
        {
            // a maximized window ignores resizing
            try { SDL_RestoreWindow(_game.Window.Handle); } catch (Exception) { }

            _game.Window.IsBorderless = true;
            ResizeBackBuffer(d.Width, d.Height);
            _game.Window.Position = Point.Zero;
        }
        else
        {
            Point size = FitToScreen(_windowedSize.X, _windowedSize.Y);
            _game.Window.IsBorderless = false;
            ResizeBackBuffer(size.X, size.Y);
            _game.Window.Position = new Point(Math.Max(0, (d.Width - size.X) / 2), 20);
        }

        _borderless = on;
        _toggleLockout = 0.5f;
    }

    // Keeps the backbuffer the same size as the window
    private void FollowWindowSize()
    {
        Rectangle client = _game.Window.ClientBounds;
        if (client.Width <= 0 || client.Height <= 0) return; // minimized

        _windowedSize = new Point(client.Width, client.Height);
        PresentationParameters pp = _game.GraphicsDevice.PresentationParameters;
        if (pp.BackBufferWidth == client.Width && pp.BackBufferHeight == client.Height) return;

        ResizeBackBuffer(client.Width, client.Height);
    }

    private void ResizeBackBuffer(int width, int height)
    {
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = height;
        _graphics.ApplyChanges();
    }
}