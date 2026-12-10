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

<<<<<<< Updated upstream
    // Uses the project's game.json settings for the window.
    public Game1()
        : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Window.IsBorderless = Config.Window.Borderless;

        screenManager = new ScreenManager();
        Components.Add(screenManager);
        menu = new GumMenuController(this, Config, StartGameplay, Exit);
=======
    private ScreenManager screenManager;

    GumService gum => GumService.Default;

    public Game1() : base("Lights Out", 1920, 1080, false)
    {
        //Window.AllowUserResizing = true;

        //screenManager = new ScreenManager();
        //Components.Add(screenManager);
>>>>>>> Stashed changes
    }

    protected override void Initialize()
    {
<<<<<<< Updated upstream

        base.Initialize();
=======
        gum.Initialize(this);
        base.Initialize();

        var mainpanel = new StackPanel();
        mainpanel.AddToRoot();  

        var playbutton = new Button();
        playbutton.Text = "Hello World!";

        mainpanel.AddChild(playbutton);

        playbutton.Click += (_,_) =>
            mainpanel.IsVisible = false;

        playbutton.UpdateState();
        //screenManager.ShowScreen(new GameplayScreen(Instance));
>>>>>>> Stashed changes
    }

    // Loads Gum after Core has created the graphics device.
    // Reference: https://docs.flatredball.com/gum/code/gum-code-reference/gumservice-gumui
    protected override void LoadContent()
    {
<<<<<<< Updated upstream
        base.LoadContent();
        menu.Initialize();
        menu.LoadContent();
=======
        //base.LoadContent();
>>>>>>> Stashed changes
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardExtended.Update();
<<<<<<< Updated upstream
        if (!gameplayStarted) menu.Update(gameTime);
=======
        gum.Update(gameTime);   
>>>>>>> Stashed changes
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
<<<<<<< Updated upstream
        if (!gameplayStarted)
            GraphicsDevice.Clear(GameConfig.ParseColor(Config.Scene.ClearColor));

=======
        gum.Draw();
>>>>>>> Stashed changes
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
