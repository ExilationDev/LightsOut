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

// The art main menu (Gum/MainMenu.gumx). Loads the pages and shows one at a time.
// Drawn into a render target at a whole-number zoom, then stretched over the window.
public class MainMenu
{
    private static GumService GumUI => GumService.Default;

    private readonly Game _game;
    private readonly GameConfig _config;
    private readonly Action _onNewGame;
    private readonly Action _onLoadGame;
    private readonly Action _onQuit;
    private readonly MenuPointer _pointer = new MenuPointer();
    private readonly Dictionary<string, MainMenu_Pages> _pages = new Dictionary<string, MainMenu_Pages>();

    private MainMenu_HomePage _home;
    private MainMenu_Pages _current;
    private StartingScreenAnimation _animation;
    private RenderTarget2D _picture;
    private int _designWidth, _designHeight; // size the art was made at in Gum
    private int _scale;
    private SpriteBatch _batch;
    private bool _shown;

    public MainMenu(Game game, GameConfig config, Action onNewGame, Action onLoadGame, Action onQuit)
    {
        _game = game;
        _config = config;
        _onNewGame = onNewGame;
        _onLoadGame = onLoadGame;
        _onQuit = onQuit;
    }

    // ---------------------------------------------------------------- setup
    public void Initialize()
    {
        string projectPath = Path.Combine(AppContext.BaseDirectory, "Gum", "MainMenu.gumx");
        var project = GumUI.Initialize(_game, projectPath);
        GumUI.ContentLoader.XnaContentManager = Core.Content;

        GumUI.CanvasWidth = project.DefaultCanvasWidth;
        GumUI.CanvasHeight = project.DefaultCanvasHeight;

        _designWidth = project.DefaultCanvasWidth;
        _designHeight = project.DefaultCanvasHeight;
        _batch = new SpriteBatch(_game.GraphicsDevice);

        var screens = new Dictionary<string, GraphicalUiElement>();
        foreach (var screen in project.Screens)
            screens[screen.Name] = screen.ToGraphicalUiElement();

        Action home = () => GoTo(SignNames.Home);

        _home = new MainMenu_HomePage(this, screens[SignNames.Home]);
        _pages[SignNames.Home] = _home;
        _pages[SignNames.NewGame] = new ButtonPage(this, screens[SignNames.NewGame],
            ("NewGameYes", StartNewGame), ("NewGameBack", home));
        _pages[SignNames.LoadGame] = new ButtonPage(this, screens[SignNames.LoadGame],
            ("LoadGameBack", home));
        _pages[SignNames.Settings] = new SettingsPage(this, screens[SignNames.Settings]);
        _pages[SignNames.Quit] = new ButtonPage(this, screens[SignNames.Quit],
            ("QuitNope", home), ("QuitYes", QuitGame));
    }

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
    public void Show()
    {
        // The file menu changes Gum's size and zoom, so reset them
        GumUI.CanvasWidth = _designWidth;
        GumUI.CanvasHeight = _designHeight;
        SystemManagers.Default.Renderer.Camera.Zoom = 1;
        GumUI.Root.UpdateLayout();

        if (!_shown)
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
        _pointer.Update(_game.GraphicsDevice.Viewport, _designWidth, _designHeight);
        _current.Update(_pointer);
    }

    // Use this instead of GumService.Draw()
    public void Draw()
    {
        GraphicsDevice device = _game.GraphicsDevice;
        MakePictureTheRightSize(device.Viewport);

        // menu into the picture, zoomed a whole number
        device.SetRenderTarget(_picture);
        device.Clear(Color.Black);
        SystemManagers.Default.Renderer.Camera.Zoom = _scale;
        GumUI.Draw();
        SystemManagers.Default.Renderer.Camera.Zoom = 1;

        // picture over the whole window
        device.SetRenderTarget(null);
        _batch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
        _batch.Draw(_picture, new Rectangle(0, 0, device.Viewport.Width, device.Viewport.Height), Color.White);
        _batch.End();
    }

    // Biggest whole-number multiple of the art that fits the window
    private void MakePictureTheRightSize(Viewport window)
    {
        int scale = Math.Max(1, Math.Min(window.Width / _designWidth, window.Height / _designHeight));
        if (_picture != null && scale == _scale) return;

        _picture?.Dispose();
        _scale = scale;
        _picture = new RenderTarget2D(_game.GraphicsDevice, _designWidth * scale, _designHeight * scale);
    }

    // ---------------------------------------------------------------- used by the pages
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