using System;
using System.IO;
using System.Linq;
using Gum;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.Art_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary;
using RenderingLibrary;

using BlendState = Microsoft.Xna.Framework.Graphics.BlendState;

namespace LightsOut.Scripts.Screens;

// the art main menu (Gum/MainMenu.gumx): the home page with its 4 signs. The signs open popups (see Game1)
// draws into a render target with whole-number zoom, then stretches it over the window
public class MainMenu_Screen
{
    private readonly Game _game;
    private readonly GameConfig _config;
    private readonly Action _onNewGame;
    private readonly Action _onLoadGame;
    private readonly Action _onSettings;
    private readonly Action _onQuit;
    private readonly MenuPointer _pointer = new MenuPointer();

    private MainMenu_HomePage _home;
    private BackgroundAnimation _background;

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

    public MainMenu_Screen(Game game, GameConfig config, Action onNewGame, Action onLoadGame, Action onSettings, Action onQuit)
    {
        _game = game;
        _config = config;
        _onNewGame = onNewGame;
        _onLoadGame = onLoadGame;
        _onSettings = onSettings;
        _onQuit = onQuit;
    }

    // loads the gum project and builds the home page
    public void Initialize()
    {
        var project = LoadGumProject();

        _designWidth = project.DefaultCanvasWidth;
        _designHeight = project.DefaultCanvasHeight;
        _batch = new SpriteBatch(_game.GraphicsDevice);

        // only the Home screen is Gum art. New Game, Load Game, Settings and Quit are popups (see FileMenu_Screen)
        GraphicalUiElement home = project.Screens.First(screen => screen.Name == SignNames.Home).ToGraphicalUiElement();
        CreateHome(home);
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

    // the home page + its animated background
    private void CreateHome(GraphicalUiElement element)
    {
        _home = new MainMenu_HomePage(this, element);

        // animated background: frames are in starting_screen_sheet.png (put it next to the .gumx)
        // it draws itself behind the Gum elements, see DrawMenuIntoPicture
        const string sheetName = "starting_screen_sheet.png";
        _background = new BackgroundAnimation(_game.GraphicsDevice, _home.Background, 192, _config.Menu.BackgroundFrameSeconds,
            Path.Combine(AppContext.BaseDirectory, _config.Menu.GumFolder, sheetName),
            Path.Combine(AppContext.BaseDirectory, "Content", "ui", sheetName),
            Path.Combine(AppContext.BaseDirectory, "Content", sheetName),
            Path.Combine(AppContext.BaseDirectory, sheetName));
    }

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
        _home.Show();
    }

    public void Hide()
    {
        if (_shown)
        {
            _home.Hide();
            _home.Element.RemoveFromRoot();
        }

        _shown = false;
        _game.IsMouseVisible = false;
    }

    public void Update(GameTime gameTime)
    {
        UpdateBackdrop(gameTime);

        if (!_shown)
        {
            return;
        }

        _pointer.Update(GetPictureArea(), _designWidth, _designHeight);
        _home.Update(_pointer);
    }

    // the popups call this too, so the cave keeps moving behind them
    public void UpdateBackdrop(GameTime gameTime)
    {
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

    // popups call this FIRST, then draw their own Gum on top (no signs, only the cave)
    public void DrawBackdrop()
    {
        GraphicsDevice device = _game.GraphicsDevice;
        MakePictureTheRightSize(device.Viewport);

        device.SetRenderTarget(_picture);
        device.Clear(Color.Black);
        _background?.DrawFull(_batch, new Rectangle(0, 0, _picture.Width, _picture.Height));

        DrawPictureOverWindow(device);
    }

    // draw the menu into the picture with whole-number zoom
    private void DrawMenuIntoPicture(GraphicsDevice device)
    {
        device.SetRenderTarget(_picture);
        device.Clear(Color.Black);

        if (_background != null)
        {
            Rectangle wholePicture = new Rectangle(0, 0, _picture.Width, _picture.Height);
            _background.Draw(_batch, _scale, wholePicture);
        }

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

        _picture?.Dispose();

        _scale = scale;
        _picture = new RenderTarget2D(_game.GraphicsDevice, _designWidth * scale, _designHeight * scale);
    }

    // the four signs of the home page call these (Game1 opens the matching popup)
    public void StartNewGame()
    {
        _onNewGame?.Invoke();
    }

    public void LoadGame()
    {
        _onLoadGame?.Invoke();
    }

    // opens the Options popup (same one as the pause menu)
    public void OpenSettings()
    {
        _onSettings?.Invoke();
    }

    public void QuitGame()
    {
        _onQuit?.Invoke();
    }
}