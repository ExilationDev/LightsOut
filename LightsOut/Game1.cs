using LightsOut.Scripts;
using LightsOut.Scripts.Screens;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGameLibrary;
using Gum;
using Gum.Forms.Controls;

namespace LightsOut;

// Hosts the menu and starts the configured gameplay screen.
// Reference: https://docs.monogame.net/api/Microsoft.Xna.Framework.Game.html
public class Game1 : Core
{
    private static readonly GameConfig Config = GameConfig.Load();
    private readonly ScreenManager screenManager;
    private readonly GumMenuController menu;
    private bool gameplayStarted;

    // Uses the project's game.json settings for the window.
    public Game1()
        : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Window.IsBorderless = Config.Window.Borderless;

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
}
