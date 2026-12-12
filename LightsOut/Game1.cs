using System;
using System.Runtime.InteropServices;
using LightsOut.Scripts;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XnaInput = Microsoft.Xna.Framework.Input; // short name, avoids clashes with MonoGame.Extended.Input
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGameLibrary;

namespace LightsOut;

// Hosts the menu and starts the configured gameplay screen.
// Reference: https://docs.monogame.net/api/Microsoft.Xna.Framework.Game.html
public class Game1 : Core
{
    private static readonly GameConfig Config = GameConfig.Load();
    private readonly ScreenManager screenManager;
    private readonly GumMenuController menu;
    private bool gameplayStarted;

    private bool borderless;
    private bool wasMaximized;
    private float toggleLockout;
    private Point windowedSize;
    private XnaInput.KeyboardState oldKeys;

    [DllImport("SDL2", EntryPoint = "SDL_GetWindowFlags")]
    private static extern uint SDL_GetWindowFlags(IntPtr window);

    [DllImport("SDL2", EntryPoint = "SDL_RestoreWindow")]
    private static extern void SDL_RestoreWindow(IntPtr window);

    private const uint SdlWindowMaximized = 0x80;

    // Uses the project's game.json settings for the window.
    public Game1()
        : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Window.IsBorderless = Config.Window.Borderless;

        borderless = Config.Window.Borderless;
        windowedSize = FitToScreen(Config.Window.Width, Config.Window.Height);
        if (!Config.Window.FullScreen)
        {
            Graphics.PreferredBackBufferWidth = windowedSize.X;
            Graphics.PreferredBackBufferHeight = windowedSize.Y;
            Graphics.ApplyChanges();
        }

        screenManager = new ScreenManager();
        Components.Add(screenManager);
        menu = new GumMenuController(this, Config, StartGameplay, Exit);
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    // Loads Gum after Core has created the graphics device.
    // Reference: https://docs.flatredball.com/gum/code/gum-code-reference/gumservice-gumui
    protected override void LoadContent()
    {
        base.LoadContent();
        menu.Initialize();
        menu.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        UpdateFullscreen(gameTime);
        KeyboardExtended.Update();
        if (!gameplayStarted) menu.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (!gameplayStarted)
            GraphicsDevice.Clear(GameConfig.ParseColor(Config.Scene.ClearColor));

        base.Draw(gameTime);
        if (!gameplayStarted) menu.Draw();
    }

    // Called when the New Game dialog's Yes button is clicked.
    // Reference: https://github.com/craftworkgames/MonoGame.Extended
    private void StartGameplay()
    {
        if (gameplayStarted) return;

        gameplayStarted = true;
        menu.Hide();
        screenManager.ShowScreen(new GameplayScreen(this));
    }

    // ================================================================== fullscreen
    // The biggest window that still fits the screen (with room for the title bar and taskbar).
    private static Point FitToScreen(int width, int height)
    {
        DisplayMode screen = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        return new Point(Math.Min(width, screen.Width - 40), Math.Min(height, screen.Height - 130));
    }

    private void UpdateFullscreen(GameTime gameTime)
    {
        XnaInput.KeyboardState keys = XnaInput.Keyboard.GetState();

        bool altHeld = keys.IsKeyDown(XnaInput.Keys.LeftAlt) || keys.IsKeyDown(XnaInput.Keys.RightAlt);
        bool f11Pressed = keys.IsKeyDown(XnaInput.Keys.F11) && oldKeys.IsKeyUp(XnaInput.Keys.F11);
        bool altEnterPressed = altHeld && keys.IsKeyDown(XnaInput.Keys.Enter) && oldKeys.IsKeyUp(XnaInput.Keys.Enter);
        oldKeys = keys;

        // Is the window maximized? (If SDL is missing, F11 still works.)
        bool maximized = false;
        try { maximized = (SDL_GetWindowFlags(Window.Handle) & SdlWindowMaximized) != 0; }
        catch (Exception) { }

        toggleLockout -= (float)gameTime.ElapsedGameTime.TotalSeconds;

        // The player clicked the window's maximize button.
        bool maximizeClicked = maximized && !wasMaximized && toggleLockout <= 0f && !borderless;
        wasMaximized = maximized;

        if (f11Pressed || altEnterPressed || maximizeClicked)
            SetBorderless(!borderless);
        else if (!borderless && toggleLockout <= 0f)
            FollowWindowSize();
    }

    // Fullscreen = no title bar, top-left corner, as big as the monitor.
    private void SetBorderless(bool on)
    {
        DisplayMode screen = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;

        if (on)
        {
            // A maximized window ignores size changes, so un-maximize it first.
            try { SDL_RestoreWindow(Window.Handle); } catch (Exception) { }

            Window.IsBorderless = true;
            Graphics.PreferredBackBufferWidth = screen.Width;
            Graphics.PreferredBackBufferHeight = screen.Height;
            Graphics.ApplyChanges();
            Window.Position = Point.Zero;
        }
        else
        {
            Point size = FitToScreen(windowedSize.X, windowedSize.Y);

            Window.IsBorderless = false;
            Graphics.PreferredBackBufferWidth = size.X;
            Graphics.PreferredBackBufferHeight = size.Y;
            Graphics.ApplyChanges();
            Window.Position = new Point(Math.Max(0, (screen.Width - size.X) / 2), 20);
        }

        borderless = on;
        toggleLockout = 0.5f;
    }

    // Keeps the game picture the same size as the window, so nothing gets cropped.
    private void FollowWindowSize()
    {
        Rectangle client = Window.ClientBounds;
        if (client.Width <= 0 || client.Height <= 0) return; // window is minimized

        windowedSize = new Point(client.Width, client.Height);

        PresentationParameters pp = GraphicsDevice.PresentationParameters;
        bool sameSize = pp.BackBufferWidth == client.Width && pp.BackBufferHeight == client.Height;
        if (sameSize) return;

        Graphics.PreferredBackBufferWidth = client.Width;
        Graphics.PreferredBackBufferHeight = client.Height;
        Graphics.ApplyChanges();
    }
}
