using System;
using Gum;
using Gum.DataTypes;
using Gum.Wireframe;
using LightsOut.MenuSupport;
using LightsOut.Scripts;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.Screens.Art_menu;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGameLibrary;

namespace LightsOut;

// main game class, switches between the menus, loading and gameplay
// note to others: stop using MonoGameLibrary it is deprecated
// but for some reason, their commits keep removing the [Obsolete] tags
public class Game1 : Core
{
    public static KeyboardStateExtended KeyboardStateExtended { get; private set; }

    private enum Stage { Entrance, FileMenu, ArtMenu, Loading, Gameplay }

    private static readonly GameConfig Config = GameConfig.Load();
    private static readonly Color ClearColor = GameConfig.ParseColorOr(Config.Scene.ClearColor, new Color(11, 24, 48));

    private readonly ScreenManager screenManager = new ScreenManager();
    private readonly WindowController windowController;
    private readonly MainMenu_Screen artMenu;
    private readonly LoadingScreen loadingScreen = new LoadingScreen();
    private readonly EntranceScreen entranceScreen = new EntranceScreen();
    private GumService GumUI => GumService.Default;

    private Stage stage = Stage.Entrance;   // Entrance muna, then File Menu, then Main Menu
    private Stage? nextStage;           // menus set this, Update switches to it
    private bool fileMenuHasBack;       // false = first file menu at start, true = opened from New Game
    private string fileMenuFolder;      // remember the gum folder for the file menu
    private FileMenu_Screen fileMenu;

    public Game1() : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        ExitOnEscape = false;   // Core quits on Esc by default, we use Esc for the pause menu
        Components.Add(screenManager);

        windowController = new WindowController(this, Graphics);
        windowController.Start(Config.Window.Width, Config.Window.Height);

        artMenu = new MainMenu_Screen(this, Config,
            onNewGame: () => { fileMenuHasBack = true; nextStage = Stage.FileMenu; },
            onLoadGame: LoadGame,
            onQuit: Exit);
    }

    protected override void Initialize()
    {
        ContentTypeReaderManager.AddTypeCreator(
            typeof(EntityDataReader).FullName,
            () => new EntityDataReader());

        base.Initialize();

        // grab the folder before the art menu changes it
        fileMenuFolder = ToolsUtilities.FileManager.RelativeDirectory;
        artMenu.Initialize();   // kailangan para ma-init ang Gum, pero hindi pa ipapakita

        nextStage = Stage.Entrance;   // entrance loading screen ang una
    }

    protected override void Update(GameTime gameTime)
    {
        windowController.Update(gameTime);
        ChangeStageIfRequested();

        KeyboardExtended.Update();
        KeyboardStateExtended = KeyboardExtended.GetState();
        GumUI.Update(gameTime);
        if (stage == Stage.ArtMenu) artMenu.Update(gameTime);
        if (stage == Stage.Loading) loadingScreen.Update(gameTime);
        if (stage == Stage.Entrance) entranceScreen.Update(gameTime);

        // music only in menus, fades out otherwise
        bool inMenus = stage == Stage.FileMenu || stage == Stage.ArtMenu;
        MenuMusic.Update((float)gameTime.ElapsedGameTime.TotalSeconds, inMenus);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (stage != Stage.Gameplay) GraphicsDevice.Clear(ClearColor);

        // this shit used to fuck me up
        // GumUI.Draw();
        base.Draw(gameTime);
        if (stage == Stage.ArtMenu) artMenu.Draw();
        else
        {
            EnsureGumMatchesViewport();
            GumUI.Draw();
        }
    }

    // switches the stage if a menu asked for one
    private void ChangeStageIfRequested()
    {
        if (nextStage == null) return;

        Stage previous = stage;
        stage = nextStage.Value;
        nextStage = null;

        if (stage != Stage.ArtMenu) artMenu.Hide();
        if (previous == Stage.Entrance && stage != Stage.Entrance) entranceScreen.Hide();

        switch (stage)
        {
            case Stage.Entrance: ShowEntranceScreen(); break;
            case Stage.FileMenu: ReturnToFileMenu(); break;
            case Stage.ArtMenu: LeaveGameplay(previous); artMenu.Show(); break;
            case Stage.Loading: ShowLoadingScreen(); break;
            case Stage.Gameplay: StartGameplay(); loadingScreen.Hide(); break;
        }
    }

    private void ShowEntranceScreen()
    {
        IsMouseVisible = false;
        ToolsUtilities.FileManager.RelativeDirectory = fileMenuFolder; // art menu changed it
        entranceScreen.Show(GraphicsDevice, () => nextStage = Stage.FileMenu);
    }

    // builds a fresh file menu screen
    private void ShowFileMenu()
    {
        IsMouseVisible = true;
        ToolsUtilities.FileManager.RelativeDirectory = fileMenuFolder;
        bool hasBack = fileMenuHasBack;
        fileMenu = new FileMenu_Screen(Instance)
        {
            ShowBackButton = hasBack,
            // at start: save picked, go to the main menu. From New Game: start the game
            OnNewGame = () => nextStage = hasBack ? Stage.Loading : Stage.ArtMenu,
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
        loadingScreen.Show(GraphicsDevice, () => nextStage = Stage.Gameplay);
    }

    // Load Game button on the main menu
    //   a save is loaded (made or picked in the file menu) -> go to the game
    //   none loaded but save files exist (after End Run)    -> pick one in the file menu
    //   no save files at all                                 -> "No save data found" page
    private void LoadGame()
    {
        bool saveIsLoaded = System.Array.IndexOf(SaveStorage.ListSaves(), GameSession.SaveName) >= 0;
        System.Console.WriteLine($"[Game1] Load Game: loaded='{GameSession.SaveName}', saves on disk={SaveStorage.ListSaves().Length}");

        if (saveIsLoaded) nextStage = Stage.Loading;
        else if (SaveStorage.ListSaves().Length > 0)
        {
            fileMenuHasBack = true;
            nextStage = Stage.FileMenu;
        }
        else artMenu.GoTo(SignNames.LoadGame);
    }

    // uses the save's seed, or the config one if none
    private void StartGameplay()
    {
        IsMouseVisible = true;
        int seed = GameSession.Seed != 0 ? GameSession.Seed : Config.Gameplay.WorldSeed;
        screenManager.ShowScreen(new GameplayScreen(Instance)
        {
            worldSeed = seed,
            OnSaveAndQuit = () => nextStage = Stage.ArtMenu   // pause menu: save is already written, back to the main menu
        });
    }

    // coming back from the game: remove the screens so gameplay stops running (and stops reading Esc)
    private void LeaveGameplay(Stage previous)
    {
        if (previous == Stage.Gameplay) screenManager.ClearScreens();
    }

    // ensures the gum viewport is fixed in 1280x720
    private void EnsureGumMatchesViewport()
    {
        const float ReferenceWidth = 1280f;
        const float ReferenceHeight = 720f;

        int viewportWidth = GraphicsDevice.Viewport.Width;
        int viewportHeight = GraphicsDevice.Viewport.Height;
        if (viewportWidth <= 0 || viewportHeight <= 0)
            return;

        float zoom = Math.Min(viewportWidth / ReferenceWidth, viewportHeight / ReferenceHeight);
        float virtualWidth = viewportWidth / zoom;
        float virtualHeight = viewportHeight / zoom;

        var camera = GumUI.Renderer.Camera;

        bool needsUpdate =
            MathF.Abs(GraphicalUiElement.CanvasWidth - virtualWidth) > 0.01f ||
            MathF.Abs(GraphicalUiElement.CanvasHeight - virtualHeight) > 0.01f ||
            MathF.Abs(GumUI.Root.Width - virtualWidth) > 0.01f ||
            MathF.Abs(GumUI.Root.Height - virtualHeight) > 0.01f ||
            camera.ClientWidth != viewportWidth ||
            camera.ClientHeight != viewportHeight ||
            MathF.Abs(camera.Zoom - zoom) > 0.001f ||
            MathF.Abs(camera.X) > 0.01f ||
            MathF.Abs(camera.Y) > 0.01f;

        if (!needsUpdate)
            return;

        GraphicalUiElement.CanvasWidth = virtualWidth;
        GraphicalUiElement.CanvasHeight = virtualHeight;

        camera.ClientWidth = viewportWidth;
        camera.ClientHeight = viewportHeight;
        camera.Zoom = zoom;
        camera.X = 0f;
        camera.Y = 0f;

        GumUI.Root.WidthUnits = DimensionUnitType.Absolute;
        GumUI.Root.HeightUnits = DimensionUnitType.Absolute;
        GumUI.Root.Width = virtualWidth;
        GumUI.Root.Height = virtualHeight;
        GumUI.Root.X = 0f;
        GumUI.Root.Y = 0f;

        GumUI.Root.UpdateLayout();
    }
}