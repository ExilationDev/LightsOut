using LightsOut.Scripts;
using LightsOut.Scripts.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Screens;
using MonoGameLibrary;

namespace LightsOut;

public class Game1 : Core
{
    private static readonly GameConfig Config = GameConfig.Load();
    private readonly ScreenManager screenManager;

    public Game1()
        : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Window.IsBorderless = Config.Window.Borderless;

        DisplayMode display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        Graphics.PreferredBackBufferWidth = display.Width;
        Graphics.PreferredBackBufferHeight = display.Height;
        Graphics.ApplyChanges();
        Window.Position = Point.Zero;

        screenManager = new ScreenManager();
        Components.Add(screenManager);
    }

    protected override void Initialize()
    {
        base.Initialize();
        screenManager.ShowScreen(new MainMenuScreen(Instance, screenManager, Config));
    }
}
