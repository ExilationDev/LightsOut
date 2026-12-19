using LightsOut.Scripts;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.Screens.Art_menu;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGameLibrary;
using Gum;
using LightsOut.MenuSupport;

namespace LightsOut;

// main game class, switches between the menus, loading and gameplay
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
    private GumService GumUI
    {
        get { return GumService.Default; }
    }

    private Stage stage = Stage.Entrance;   // Entrance muna, then File Menu, then Main Menu
    private Stage? nextStage;           // menus set this, Update switches to it
    private bool fileMenuHasBack;       // false = first file menu at start, true = opened from New Game
    private MenuPage fileMenuPage = MenuPage.Saves; // the popup the file menu opens on (the main menu asks for the others)
    private string fileMenuFolder;      // remember the gum folder for the file menu
    private FileMenu_Screen fileMenu;

    // the cave shows behind every file menu page
    private bool ShowCaveBehindPopup
    {
        get { return stage == Stage.FileMenu; }
    }

    public Game1() : base(Config.Window.Title, Config.Window.Width, Config.Window.Height, Config.Window.FullScreen)
    {
        Window.AllowUserResizing = Config.Window.AllowUserResizing;
        ExitOnEscape = false;   // Core quits on Esc by default, we use Esc for the pause menu
        Components.Add(screenManager);

        windowController = new WindowController(this, Graphics);
        windowController.Start(Config.Window.Width, Config.Window.Height);

        artMenu = new MainMenu_Screen(this, Config);
    }

    protected override void Initialize()
    {
        ContentTypeReaderManager.AddTypeCreator(typeof(EntityDataReader).FullName, CreateEntityDataReader);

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
        if (stage == Stage.ArtMenu)
        {
            artMenu.Update(gameTime);
            OpenClickedSign();
            if (KeyboardStateExtended.WasKeyPressed(Keys.Escape)) OpenPopup(MenuPage.Quit); // Esc = the Quit popup
        }
        if (ShowCaveBehindPopup) artMenu.UpdateBackdrop(gameTime);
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

        base.Draw(gameTime);
        if (stage == Stage.ArtMenu)
        {
            artMenu.Draw();
            return;
        }

        if (ShowCaveBehindPopup) artMenu.DrawBackdrop();   // cave first
        GumUI.Draw();                                      // then the popup on top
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
        entranceScreen.Show(GraphicsDevice, GoToFileMenu);
    }

    // builds a fresh file menu screen
    private void ShowFileMenu()
    {
        IsMouseVisible = true;
        ToolsUtilities.FileManager.RelativeDirectory = fileMenuFolder;
        MenuPage page = fileMenuPage;
        fileMenuPage = MenuPage.Saves;

        fileMenu = new FileMenu_Screen(Instance)
        {
            ShowBackButton = fileMenuHasBack,
            Page = page,
            // a save was picked or created: back to the main menu (Load Game starts it)
            OnNewGame = GoToMainMenu,
            OnBackToMainMenu = GoToMainMenu,
            OnConfirm = ConfirmPopup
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
        loadingScreen.Show(GraphicsDevice, GoToGameplay);
    }

    private ContentTypeReader CreateEntityDataReader()
    {
        return new EntityDataReader();
    }

    // the screens call these when they are done, Update then switches the stage
    private void GoToMainMenu()
    {
        nextStage = Stage.ArtMenu;
    }

    private void GoToFileMenu()
    {
        nextStage = Stage.FileMenu;
    }

    private void GoToGameplay()
    {
        nextStage = Stage.Gameplay;
    }

    // the main menu only remembers which sign was clicked, here we decide what it does
    private void OpenClickedSign()
    {
        string sign = artMenu.TakeClickedSign();

        if (sign == SignNames.NewGame) OpenPopup(MenuPage.NewGame);
        else if (sign == SignNames.LoadGame) LoadGame();
        else if (sign == SignNames.Settings) OpenPopup(MenuPage.Options);
        else if (sign == SignNames.Quit) OpenPopup(MenuPage.Quit);
    }

    // "Yes" on a popup: Quit closes the game, New Game opens the save picker
    private void ConfirmPopup()
    {
        if (fileMenu.Page == MenuPage.Quit) Exit();
        else OpenNewGameSaves();
    }

    // the signs of the main menu open popups. They are all made by the file menu screen
    private void OpenPopup(MenuPage page)
    {
        fileMenuPage = page;
        nextStage = Stage.FileMenu;
    }

    // the save picker with a Back button (the first one at game start has none)
    private void OpenSavePicker(MenuPage page)
    {
        fileMenuHasBack = true;
        OpenPopup(page);
    }

    // "Yes" on New Game: pick or create a save file, its save state is replaced
    private void OpenNewGameSaves()
    {
        OpenSavePicker(MenuPage.NewGameSaves);
    }

    // Load Game button on the main menu: loads the SAVE STATE of the current save file
    //   the loaded save file has a state -> go to the game
    //   no save file is loaded yet       -> pick one in the file menu
    //   no state / no save files         -> "No save data found" popup
    private void LoadGame()
    {
        bool saveIsLoaded = System.Array.IndexOf(SaveStorage.ListSaves(), GameSession.SaveName) >= 0;

        if (saveIsLoaded && GameSession.Progress != null) nextStage = Stage.Loading;
        else if (!saveIsLoaded && SaveStorage.ListSaves().Length > 0) OpenSavePicker(MenuPage.Saves);
        else OpenPopup(MenuPage.NoSaves);
    }

    // uses the save's seed, or the config one if none
    private void StartGameplay()
    {
        int seed = GameSession.Seed != 0 ? GameSession.Seed : Config.Gameplay.WorldSeed;
        screenManager.ShowScreen(new GameplayScreen(Instance)
        {
            worldSeed = seed,
            OnSaveAndQuit = GoToMainMenu   // pause menu: save is already written, back to the main menu
        });
    }

    // coming back from the game: remove the screens so gameplay stops running (and stops reading Esc)
    private void LeaveGameplay(Stage previous)
    {
        if (previous == Stage.Gameplay) screenManager.ClearScreens();
    }
}