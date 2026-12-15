using LightsOut.Scripts;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.Screens.Art_menu;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGameLibrary;
using Gum;

namespace LightsOut;

// main game class, switches between the menus, loading and gameplay
public class Game1 : Core
{
    private enum Stage { FileMenu, ArtMenu, Loading, Gameplay }

    private static readonly GameConfig Config = GameConfig.Load();
    private static readonly Color ClearColor = GameConfig.ParseColorOr(Config.Scene.ClearColor, new Color(11, 24, 48));

    private readonly ScreenManager screenManager = new ScreenManager();
    private readonly WindowController windowController;
    private readonly MainMenu artMenu;
    private readonly LoadingScreen loadingScreen = new LoadingScreen();
    private GumService GumUI => GumService.Default;

    private Stage stage = Stage.ArtMenu;
    private Stage? nextStage;           // menus set this, Update switches to it
    private string fileMenuFolder;      // remember the gum folder for the file menu
    private FileMenu_Screen fileMenu;

    public Game1() : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Components.Add(screenManager);

        windowController = new WindowController(this, Graphics);
        windowController.Start(Config.Window.Width, Config.Window.Height);

        artMenu = new MainMenu(this, Config,
            onNewGame: () => nextStage = Stage.FileMenu,
            onLoadGame: () => nextStage = Stage.Loading,
            onQuit: Exit);
    }

    protected override void Initialize()
    {
        base.Initialize();

        // grab the folder before the art menu changes it
        fileMenuFolder = ToolsUtilities.FileManager.RelativeDirectory;
        artMenu.Initialize();

        nextStage = Stage.ArtMenu;
    }

    protected override void Update(GameTime gameTime)
    {
        windowController.Update(gameTime);
        ChangeStageIfRequested();

        KeyboardExtended.Update();
        GumUI.Update(gameTime);
        if (stage == Stage.ArtMenu) artMenu.Update(gameTime);
        if (stage == Stage.Loading) loadingScreen.Update(gameTime);

        // music only in menus, fades out otherwise
        bool inMenus = stage == Stage.FileMenu || stage == Stage.ArtMenu;
        MenuMusic.Update((float)gameTime.ElapsedGameTime.TotalSeconds, inMenus);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (stage != Stage.Gameplay) GraphicsDevice.Clear(ClearColor);

        base.Draw(gameTime);
        if (stage == Stage.ArtMenu) artMenu.Draw();
        else GumUI.Draw();
    }

    // switches the stage if a menu asked for one
    private void ChangeStageIfRequested()
    {
        if (nextStage == null) return;

        stage = nextStage.Value;
        nextStage = null;

        if (stage != Stage.ArtMenu) artMenu.Hide();

        switch (stage)
        {
            case Stage.FileMenu: ReturnToFileMenu(); break;
            case Stage.ArtMenu: artMenu.Show(); break;
            case Stage.Loading: ShowLoadingScreen(); break;
            case Stage.Gameplay: StartGameplay(); loadingScreen.Hide(); break;
        }
    }

    // builds a fresh file menu screen
    private void ShowFileMenu()
    {
        IsMouseVisible = true;
        ToolsUtilities.FileManager.RelativeDirectory = fileMenuFolder;
        fileMenu = new FileMenu_Screen(Instance)
        {
            OnNewGame = () => nextStage = Stage.Loading,
            OnBackToMainMenu = () => nextStage = Stage.ArtMenu
        };
        screenManager.ShowScreen(fileMenu);
    }

    // clear the old gum stuff then open the file menu
    private void ReturnToFileMenu()
    {
        GumUI.Root.Children.Clear();
        ShowFileMenu();
    }

    private void ShowLoadingScreen()
    {
        IsMouseVisible = false;
        loadingScreen.Show(GraphicsDevice, () => nextStage = Stage.Gameplay);
    }

    // uses the save's seed, or the config one if none
    private void StartGameplay()
    {
        int seed = GameSession.Seed != 0 ? GameSession.Seed : Config.Gameplay.WorldSeed;
        screenManager.ShowScreen(new GameplayScreen(Instance) { worldSeed = seed });
    }
}