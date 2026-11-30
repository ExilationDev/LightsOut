using LightsOut.Scripts.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Screens;
using MonoGameLibrary;

// References:
// [MGSCREENS] MonoGame.Extended - Screens:
// https://docs.monogame.net/articles/tutorials/building_2d_games/17_screens/index.html
// [MG20] MonoGame Ch. 20 - Implementing UI with Gum:
// https://docs.monogame.net/articles/tutorials/building_2d_games/20_implementing_ui_with_gum/index.html
// [MG21] MonoGame Ch. 21 - Customizing Gum UI:
// https://docs.monogame.net/articles/tutorials/building_2d_games/21_customizing_gum_ui/index.html
// [MGRT] MonoGame Community - Pixel Art Resolution Scaling:
// https://community.monogame.net/t/pixel-art-resolution-scaling/15272
// [MGANIM] MonoGame - Animating a Sprite:
// https://docs.monogame.net/articles/getting_to_know/howto/graphics/HowTo_Animate_Sprite.html
// [CONTENT] MonoGame Community - Content.Load path:
// https://community.monogame.net/t/content-load-path/19828
// [C#] Microsoft coding conventions:
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

namespace LightsOut.Scripts.Screens;

public class MainMenuScreen : GameScreen
{
    private readonly GameConfig config;
    private readonly ScreenManager screenManager;
    private readonly Color clearColor;
    private MainMenu menu;
    private GumMenu gumMenu;
    private RenderTarget2D sceneTarget;

    public MainMenuScreen(Game game, ScreenManager screenManager, GameConfig config) : base(game)
    {
        // [MGSCREENS] Keep the injected manager/config rather than constructing game data here.
        this.screenManager = screenManager;
        this.config = config;
        // [C#] Parse the configured color once instead of hardcoding a clear color.
        clearColor = GameConfig.ParseColor(config.Scene.ClearColor);
    }

    public override void Initialize()
    {
        base.Initialize();

        // [MGSCREENS] Build this screen's own background and Gum UI objects.
        menu = new MainMenu(config);
        gumMenu = new GumMenu(config);
        // [C#] Translate Gum's requested actions into screen-manager/game actions.
        gumMenu.PlayRequested += HandlePlayRequested;
        gumMenu.QuitRequested += HandleQuitRequested;
        // [MG20] The main menu needs a cursor for Gum hover/click input.
        Game.IsMouseVisible = true;
    }

    public override void LoadContent()
    {
        // [MGANIM][CONTENT] Load the cave strip and Gum icon textures through ContentManager.
        menu.LoadContent(Content);
        gumMenu.LoadContent(Game, Content);
        // [MGRT] Render the background at the scene resolution before scaling to the window.
        sceneTarget = new RenderTarget2D(GraphicsDevice, config.Scene.Width, config.Scene.Height);
        base.LoadContent();
    }

    public override void Update(GameTime gameTime)
    {
        // [MGANIM] Advance the cave strip using the configured frame time.
        menu.UpdateBackground(gameTime);
        // [MG21] Update Gum input and the menu hover animation.
        gumMenu.Update(gameTime);
    }

    public override void Draw(GameTime gameTime)
    {
        // [MGRT] Pass 1: render the scene to the small pixel-art target.
        GraphicsDevice.SetRenderTarget(sceneTarget);
        GraphicsDevice.Clear(clearColor);

        // [MGANIM] Draw only the cave background at native scene resolution.
        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        menu.DrawBackground(Core.SpriteBatch);
        Core.SpriteBatch.End();

        // [MGRT] Pass 2: scale that target to the full window without smoothing pixels.
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(clearColor);

        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        Core.SpriteBatch.Draw(sceneTarget, GraphicsDevice.Viewport.Bounds, Color.White);
        Core.SpriteBatch.End();

        // [MG21] Draw Gum at window resolution so its zoom remains sharp and input-aware.
        gumMenu.Draw();
    }

    private void HandlePlayRequested()
    {
        // [MGSCREENS] Stop drawing this menu before replacing it with gameplay.
        gumMenu.Hide();
        screenManager.ShowScreen(new GameplayScreen(Game, config));
    }

    private void HandleQuitRequested()
    {
        // [MGSCREENS] Quit is an application-level action requested by the menu UI.
        Game.Exit();
    }
}
