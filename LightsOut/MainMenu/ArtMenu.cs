using System;
using System.Collections.Generic;
using System.IO;
using Gum;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary;
using RenderingLibrary;

namespace LightsOut.Scripts.Screens.Art_menu;

/// <summary>
/// The art main menu (made in the Gum editor: Gum/MainMenu.gumx).
/// It only loads the pages and shows one at a time. What each page does is in HomePage and Dialog_Pages.
///
/// Game1 uses it like this:
///   Initialize() and LoadContent() once  ->  Show() / Hide()  ->  Update() every frame while shown.
/// </summary>
public class ArtMenu
{
    private static GumService GumUI => GumService.Default;

    private readonly Game _game;
    private readonly GameConfig _config;
    private readonly Action _onNewGame;   // the "New Game -> Yes" button
    private readonly Action _onLoadGame;  // the "Load Game" sign
    private readonly Action _onQuit;      // the "Quit -> Yes" button
    private readonly MenuPointer _pointer = new MenuPointer();
    private readonly Dictionary<string, MenuPage> _pages = new Dictionary<string, MenuPage>();

    private float _designWidth;           // the width the menu was drawn at in the Gum editor
    private HomePage _home;
    private MenuPage _current;            // the page that is shown now
    private StartingScreenAnimation _animation;
    private bool _shown;

    public ArtMenu(Game game, GameConfig config, Action onNewGame, Action onLoadGame, Action onQuit)
    {
        _game = game;
        _config = config;
        _onNewGame = onNewGame;
        _onLoadGame = onLoadGame;
        _onQuit = onQuit;
    }

    // ---------------------------------------------------------------- setup (once)
    /// <summary>Loads the Gum project and builds the pages. Nothing is shown yet.</summary>
    public void Initialize()
    {
        string projectPath = Path.Combine(AppContext.BaseDirectory, "Gum", "MainMenu.gumx");
        var project = GumUI.Initialize(_game, projectPath);
        GumUI.ContentLoader.XnaContentManager = Core.Content;

        GumUI.CanvasWidth = project.DefaultCanvasWidth;
        GumUI.CanvasHeight = project.DefaultCanvasHeight;

        _designWidth = GumUI.CanvasWidth;

        Viewport viewport = _game.GraphicsDevice.Viewport;
        float zoom = Math.Min(viewport.Width / GumUI.CanvasWidth, viewport.Height / GumUI.CanvasHeight);
        GumUI.EnableZoomToWindow(WindowZoomMode.HeightDominant, zoom);

        // one Gum screen per page
        var screens = new Dictionary<string, GraphicalUiElement>();
        foreach (var screen in project.Screens)
            screens[screen.Name] = screen.ToGraphicalUiElement();

        Action home = () => GoTo(Pages.Home);

        _home = new HomePage(this, screens[Pages.Home]);
        _pages[Pages.Home] = _home;
        _pages[Pages.NewGame] = new ButtonPage(this, screens[Pages.NewGame],
            ("NewGameYes", StartNewGame), ("NewGameBack", home));
        _pages[Pages.LoadGame] = new ButtonPage(this, screens[Pages.LoadGame],
            ("LoadGameBack", home));
        _pages[Pages.Settings] = new SettingsPage(this, screens[Pages.Settings]);
        _pages[Pages.Quit] = new ButtonPage(this, screens[Pages.Quit],
            ("QuitNope", home), ("QuitYes", QuitGame));
    }

    /// <summary>Loads the background picture and starts its animation.</summary>
    public void LoadContent()
    {
        Texture2D sheet = Core.Content.Load<Texture2D>(_config.Menu.BackgroundPath);
        _animation = new StartingScreenAnimation(
            _home.Background,
            sheet.Width,
            _config.Scene.Width,
            _config.Menu.BackgroundFrameSeconds);
    }

    // ---------------------------------------------------------------- show / hide
    /// <summary>Shows the menu on its home page.</summary>
    public void Show()
    {
        if (!_shown)
        {
            _home.Element.AddToRoot(); // the background stays here the whole time
            _shown = true;
        }

        _pointer.IgnoreClicksUntilReleased(); // don't click a sign with the click that opened the menu
        _game.IsMouseVisible = true;
        GoTo(Pages.Home);
    }

    /// <summary>Takes the menu off the screen (the game or another menu takes over).</summary>
    public void Hide()
    {
        _current?.Hide();
        _current = null;

        if (_shown) _home.Element.RemoveFromRoot();
        _shown = false;

        _game.IsMouseVisible = false;
    }

    // ---------------------------------------------------------------- every frame
    public void Update(GameTime gameTime)
    {
        if (_current == null) return;

        _animation?.Update(gameTime);
        _pointer.Update();
        CenterPages();
        _current.Update(_pointer);
    }

    // If the window is wider than the art, put the art in the middle (black bars on both sides).
    private void CenterPages()
    {
        float zoom = SystemManagers.Default.Renderer.Camera.Zoom;
        float x = Math.Max(0, (_game.GraphicsDevice.Viewport.Width / zoom - _designWidth) / 2);
        foreach (MenuPage page in _pages.Values) page.Element.X = x;
    }

    // ---------------------------------------------------------------- used by the pages
    /// <summary>Switch to another page (see Pages).</summary>
    public void GoTo(string pageName)
    {
        _current?.Hide();
        _current = _pages[pageName];
        _current.Show();
    }

    public void StartNewGame() => _onNewGame?.Invoke();

    public void LoadGame() => _onLoadGame?.Invoke();

    public void QuitGame() => _onQuit?.Invoke();
}