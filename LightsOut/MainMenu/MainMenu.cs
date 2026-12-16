using System;
using System.Collections.Generic;
using System.IO;
using Gum;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary;
using RenderingLibrary;

using BlendState = Microsoft.Xna.Framework.Graphics.BlendState;

namespace LightsOut.Scripts.Screens.Art_menu;

// the art main menu (Gum/MainMenu.gumx), loads the pages and shows one at a time
// draws into a render target with whole-number zoom, then stretches it over the window
public class MainMenu
{
    private readonly Game _game;
    private readonly GameConfig _config;
    private readonly Action _onNewGame;
    private readonly Action _onLoadGame;
    private readonly Action _onQuit;
    private readonly MenuPointer _pointer = new MenuPointer();
    private readonly Dictionary<string, MainMenu_Pages> _pages = new Dictionary<string, MainMenu_Pages>();

    private MainMenu_HomePage _home;
    private BackgroundAnimation _background;
    private MainMenu_Pages _current;

    private RenderTarget2D _picture;
    private int _designWidth;   // art size from gum
    private int _designHeight;
    private int _scale;
    private SpriteBatch _batch;
    private bool _shown;

    private GumService GumUI
    {
        get { return GumService.Default; }
    }

    public MainMenu(Game game, GameConfig config, Action onNewGame, Action onLoadGame, Action onQuit)
    {
        _game = game;
        _config = config;
        _onNewGame = onNewGame;
        _onLoadGame = onLoadGame;
        _onQuit = onQuit;
    }

    // loads the gum project and builds the pages
    public void Initialize()
    {
        var project = LoadGumProject();

        _designWidth = project.DefaultCanvasWidth;
        _designHeight = project.DefaultCanvasHeight;
        _batch = new SpriteBatch(_game.GraphicsDevice);

        Dictionary<string, GraphicalUiElement> screens = new Dictionary<string, GraphicalUiElement>();

        foreach (var screen in project.Screens)
        {
            screens[screen.Name] = screen.ToGraphicalUiElement();
        }

        CreatePages(screens);
    }

    private Gum.DataTypes.GumProjectSave LoadGumProject()
    {
        string projectPath = Path.Combine(
            AppContext.BaseDirectory,
            _config.Menu.GumFolder,
            _config.Menu.GumProjectFile);

        var project = GumUI.Initialize(_game, projectPath);
        GumUI.ContentLoader.XnaContentManager = Core.Content;

        GumUI.CanvasWidth = project.DefaultCanvasWidth;
        GumUI.CanvasHeight = project.DefaultCanvasHeight;
        return project;
    }

    // one page per gum screen
    private void CreatePages(Dictionary<string, GraphicalUiElement> screens)
    {
        _home = new MainMenu_HomePage(this, screens[SignNames.Home]);
        _pages[SignNames.Home] = _home;

        // animated background: frames are in starting_screen_sheet.png (put it next to the .gumx)
        // it draws itself behind the Gum elements, see DrawMenuIntoPicture
        const string sheetName = "starting_screen_sheet.png";
        _background = new BackgroundAnimation(_game.GraphicsDevice, _home.Background, 192, _config.Menu.BackgroundFrameSeconds,
            Path.Combine(AppContext.BaseDirectory, _config.Menu.GumFolder, sheetName),
            Path.Combine(AppContext.BaseDirectory, "Content", "ui", sheetName),
            Path.Combine(AppContext.BaseDirectory, "Content", sheetName),
            Path.Combine(AppContext.BaseDirectory, sheetName));

        _pages[SignNames.NewGame] = CreateNewGamePage(screens[SignNames.NewGame]);
        _pages[SignNames.LoadGame] = CreateLoadGamePage(screens[SignNames.LoadGame]);
        _pages[SignNames.Settings] = new SettingsPage(this, screens[SignNames.Settings]);
        _pages[SignNames.Quit] = CreateQuitPage(screens[SignNames.Quit]);
    }

    private MainMenu_Pages CreateNewGamePage(GraphicalUiElement element) =>
        new ButtonPage(this, element, ("NewGameYes", StartNewGame), ("NewGameBack", GoHome));

    private MainMenu_Pages CreateLoadGamePage(GraphicalUiElement element) =>
        new ButtonPage(this, element, ("LoadGameBack", GoHome));

    private MainMenu_Pages CreateQuitPage(GraphicalUiElement element) =>
        new ButtonPage(this, element, ("QuitNope", GoHome), ("QuitYes", QuitGame));

    public void Show()
    {
        // file menu changed gum's size and zoom, so reset them
        GumUI.CanvasWidth = _designWidth;
        GumUI.CanvasHeight = _designHeight;
        SystemManagers.Default.Renderer.Camera.Zoom = 1;
        GumUI.Root.UpdateLayout();

        if (_shown == false)
        {
            _home.Element.AddToRoot();
            _shown = true;
        }

        _pointer.IgnoreClicksUntilReleased();
        _game.IsMouseVisible = true;
        GoTo(SignNames.Home);
    }

    public void Hide()
    {
        if (_current != null)
        {
            _current.Hide();
        }

        _current = null;

        if (_shown)
        {
            _home.Element.RemoveFromRoot();
        }

        _shown = false;
        _game.IsMouseVisible = false;
    }

    public void Update(GameTime gameTime)
    {
        if (_current == null)
        {
            return;
        }

        _pointer.Update(GetPictureArea(), _designWidth, _designHeight);
        _current.Update(_pointer);
        _background?.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    // used instead of GumService.Draw()
    public void Draw()
    {
        GraphicsDevice device = _game.GraphicsDevice;
        MakePictureTheRightSize(device.Viewport);

        DrawMenuIntoPicture(device);
        DrawPictureOverWindow(device);
    }

    // draw the menu into the picture with whole-number zoom
    private void DrawMenuIntoPicture(GraphicsDevice device)
    {
        device.SetRenderTarget(_picture);
        device.Clear(Color.Black);

        _background?.Draw(_batch, _scale, new Rectangle(0, 0, _picture.Width, _picture.Height));

        SystemManagers.Default.Renderer.Camera.Zoom = _scale;
        GumUI.Draw();
        SystemManagers.Default.Renderer.Camera.Zoom = 1;
    }

    // stretch the picture over the window
    private void DrawPictureOverWindow(GraphicsDevice device)
    {
        device.SetRenderTarget(null);
        device.Clear(Color.Black);

        _batch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
        _batch.Draw(_picture, GetPictureArea(), Color.White);
        _batch.End();
    }

    // where the picture goes in the window, same scale on X and Y (no stretching)
    // FillWindow true = fills the window, edges get cropped
    // FillWindow false = shows everything, may have black bars
    private Rectangle GetPictureArea()
    {
        PresentationParameters window = _game.GraphicsDevice.PresentationParameters;

        float scaleByWidth = window.BackBufferWidth / (float)_designWidth;
        float scaleByHeight = window.BackBufferHeight / (float)_designHeight;

        float scale = Math.Min(scaleByWidth, scaleByHeight);

        if (_config.Menu.FillWindow)
        {
            scale = Math.Max(scaleByWidth, scaleByHeight);
        }

        int width = (int)MathF.Round(_designWidth * scale);
        int height = (int)MathF.Round(_designHeight * scale);
        int left = (window.BackBufferWidth - width) / 2;
        int top = (window.BackBufferHeight - height) / 2;

        return new Rectangle(left, top, width, height);
    }

    // biggest whole number zoom that fits the window, remakes the render target if it changed
    private void MakePictureTheRightSize(Viewport window)
    {
        int scaleByWidth = window.Width / _designWidth;
        int scaleByHeight = window.Height / _designHeight;
        int scale = Math.Max(1, Math.Min(scaleByWidth, scaleByHeight));

        if (_picture != null && scale == _scale)
        {
            return;
        }

        if (_picture != null)
        {
            _picture.Dispose();
        }

        _scale = scale;
        _picture = new RenderTarget2D(_game.GraphicsDevice, _designWidth * scale, _designHeight * scale);
    }

    // used by the pages
    public void GoTo(string pageName)
    {
        if (_current != null)
        {
            _current.Hide();
        }

        _current = _pages[pageName];
        _current.Show();
    }

    private void GoHome()
    {
        GoTo(SignNames.Home);
    }

    public void StartNewGame()
    {
        if (_onNewGame != null)
        {
            _onNewGame();
        }
    }

    public void LoadGame()
    {
        if (_onLoadGame != null)
        {
            _onLoadGame();
        }
    }

    public void QuitGame()
    {
        if (_onQuit != null)
        {
            _onQuit();
        }
    }
}