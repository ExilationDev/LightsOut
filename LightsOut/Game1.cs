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

// Runs the stages: FileMenu -> ArtMenu -> Gameplay.
public class Game1 : Core
{
    private enum Stage { FileMenu, ArtMenu, Gameplay }

    private static readonly GameConfig Config = GameConfig.Load();
    private static readonly Color ClearColor = GameConfig.ParseColorOr(Config.Scene.ClearColor, new Color(11, 24, 48));

    private readonly ScreenManager screenManager = new ScreenManager();
    private readonly WindowController windowController;
    private readonly MainMenu artMenu;
    private GumService GumUI => GumService.Default;

    private Stage stage = Stage.FileMenu;
    private Stage? nextStage;           // set by the menus, handled in Update
    private string fileMenuFolder;      // Gum folder the file menu needs
    private FileMenu_Screen fileMenu;

    public Game1() : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Components.Add(screenManager);

        windowController = new WindowController(this, Graphics);
        windowController.Start(Config.Window.Width, Config.Window.Height);

        artMenu = new MainMenu(this, Config,
            onNewGame: () => nextStage = Stage.FileMenu,
            onLoadGame: () => nextStage = Stage.Gameplay,
            onQuit: Exit);
    }

    protected override void Initialize()
    {
        base.Initialize();

        // Save the folder first: loading the art menu changes it
        fileMenuFolder = ToolsUtilities.FileManager.RelativeDirectory;
        artMenu.Initialize();
        artMenu.LoadContent();

        ShowFileMenu();
    }

    protected override void Update(GameTime gameTime)
    {
        windowController.Update(gameTime);
        ChangeStageIfRequested();

        KeyboardExtended.Update();
        GumUI.Update(gameTime);
        if (stage == Stage.ArtMenu) artMenu.Update(gameTime);
        if (stage == Stage.FileMenu) fileMenu?.GoToStartDatabase();

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (stage != Stage.Gameplay) GraphicsDevice.Clear(ClearColor);

        base.Draw(gameTime);
        if (stage == Stage.ArtMenu) artMenu.Draw();
        else GumUI.Draw();
    }

    // ---------------------------------------------------------------- stages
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
            case Stage.Gameplay: StartGameplay(); break;
        }
    }

    private void ShowFileMenu()
    {
        IsMouseVisible = true;
        ToolsUtilities.FileManager.RelativeDirectory = fileMenuFolder;
        fileMenu = new FileMenu_Screen(Instance)
        {
            OnNewGame = () => nextStage = Stage.ArtMenu,
            OnBackToMainMenu = () => nextStage = Stage.ArtMenu
        };
        screenManager.ShowScreen(fileMenu);
    }

    // New Game -> Yes: file menu again, straight to "New Save File"
    private void ReturnToFileMenu()
    {
        GumUI.Root.Children.Clear();
        ShowFileMenu();
        fileMenu.StartDatabase = GameSession.DatabaseName;
    }

    private void StartGameplay()
    {
        int seed = GameSession.Seed != 0 ? GameSession.Seed : Config.Gameplay.WorldSeed;
        screenManager.ShowScreen(new GameplayScreen(Instance) { worldSeed = seed });
    }
}