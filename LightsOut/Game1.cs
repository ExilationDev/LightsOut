using System;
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

/// <summary>
/// The game itself. It only hands over from one UI to the next:
///   FileMenu -> ArtMenu -> Gameplay
/// The two menus never use each other. When one is finished it only tells Game1 which stage comes next.
/// </summary>
public class Game1 : Core
{
    private enum Stage { FileMenu, ArtMenu, Gameplay }

    private static readonly GameConfig Config = GameConfig.Load(); // config/game.json
    private static readonly Color ClearColor = GameConfig.ParseColorOr(Config.Scene.ClearColor, new Color(11, 24, 48));

    private readonly ScreenManager screenManager = new ScreenManager();
    private readonly WindowController windowController;
    private readonly ArtMenu artMenu;
    private GumService GumUI => GumService.Default;

    private Stage stage = Stage.FileMenu;   // the game starts on the database menu
    private Stage? nextStage;               // set by the menus, handled at the start of Update
    private string fileMenuFolder;          // where the file menu looks for its files
    private MainMenuScreen fileMenu;        // the database menu that is open now
    private bool fittingWindow;             // true while we resize the window ourselves

    public Game1() : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        Window.ClientSizeChanged += (_, _) => FitWindowToArt(); // also while the player drags the window edge
        Components.Add(screenManager);

        windowController = new WindowController(this, Graphics);
        windowController.Start(Config.Window.Width, Config.Window.Height);

        artMenu = new ArtMenu(this, Config,
            onNewGame: () => nextStage = Stage.FileMenu,
            onLoadGame: () => nextStage = Stage.Gameplay,
            onQuit: Exit);
    }

    protected override void Initialize()
    {
        base.Initialize();

        // Loading the Gum project changes Gum's relative folder, so remember the file menu's one first.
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

    // ================================================================== stages
    private void ChangeStageIfRequested()
    {
        if (nextStage == null) return;

        stage = nextStage.Value;
        nextStage = null;

        if (stage != Stage.ArtMenu) artMenu.Hide(); // leaving the art menu, whatever comes next

        switch (stage)
        {
            case Stage.FileMenu: ReturnToFileMenu(); break;
            case Stage.ArtMenu: artMenu.Show(); FitWindowToArt(); break;
            case Stage.Gameplay: StartGameplay(); break;
        }
    }

    // The art menu is made for one shape. Give the window that shape, so the menu fits with no stretching.
    private void FitWindowToArt()
    {
        if (stage != Stage.ArtMenu || fittingWindow || Graphics.IsFullScreen) return;

        int height = Window.ClientBounds.Height;
        int width = (int)MathF.Round(height * artMenu.Aspect);
        if (height <= 0 || Math.Abs(width - Window.ClientBounds.Width) < 2) return; // minimized, or already the right shape

        fittingWindow = true; // ApplyChanges triggers ClientSizeChanged again: ignore it
        Graphics.PreferredBackBufferWidth = width;
        Graphics.PreferredBackBufferHeight = height;
        Graphics.ApplyChanges();
        fittingWindow = false;
    }

    // 1. Database menu. Its Apply button ends it and the art menu comes next.
    private void ShowFileMenu()
    {
        IsMouseVisible = true;
        ToolsUtilities.FileManager.RelativeDirectory = fileMenuFolder;
        fileMenu = new MainMenuScreen(Instance)
        {
            OnNewGame = () => nextStage = Stage.ArtMenu,
            OnBackToMainMenu = () => nextStage = Stage.ArtMenu
        };
        screenManager.ShowScreen(fileMenu);
    }

    // New Game -> Yes: open the database menu again, straight to "New Save File".
    private void ReturnToFileMenu()
    {
        GumUI.Root.Children.Clear(); // no leftovers under the new file menu
        ShowFileMenu();
        fileMenu.StartDatabase = GameSession.DatabaseName;
    }

    // 3. Gameplay, using what the database menu chose (GameSession).
    private void StartGameplay()
    {
        int seed = GameSession.Seed != 0 ? GameSession.Seed : Config.Gameplay.WorldSeed;
        screenManager.ShowScreen(new GameplayScreen(Instance) { worldSeed = seed });
    }
}