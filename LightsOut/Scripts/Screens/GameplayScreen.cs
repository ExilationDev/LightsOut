using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Screens;
using MonoGame.Extended.ViewportAdapters;
using MonoGameLibrary;

// References:
// [MGSCREENS] MonoGame Ch. 17 - Screens:
// https://docs.monogame.net/articles/tutorials/building_2d_games/17_screens/index.html
// [MGCAMERA] MonoGame.Extended - Orthographic Camera:
// https://www.monogameextended.net/docs/features/camera/orthographic-camera/
// [MGTIME] MonoGame - GameTime:
// https://docs.monogame.net/api/Microsoft.Xna.Framework.GameTime.html
// [MGBATCH] MonoGame - SpriteBatch:
// https://docs.monogame.net/api/Microsoft.Xna.Framework.Graphics.SpriteBatch.html
// [MGGAME] MonoGame - Game properties:
// https://docs.monogame.net/api/Microsoft.Xna.Framework.Game.html
// [MGANIM] MonoGame - Animating a Sprite:
// https://docs.monogame.net/articles/getting_to_know/howto/graphics/HowTo_Animate_Sprite.html
// [MGPIXEL] MonoGame Community - Pixel Art Resolution Scaling:
// https://community.monogame.net/t/pixel-art-resolution-scaling/15272
// [CONTENT] MonoGame Community - Content.Load path:
// https://community.monogame.net/t/content-load-path/19828
// [C#] Microsoft coding conventions:
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

namespace LightsOut.Scripts.Screens;

public class GameplayScreen : GameScreen
{
    private readonly GameConfig config;
    private readonly Color clearColor;
    private Player player;
    private OrthographicCamera camera;

    public GameplayScreen(Game game, GameConfig config) : base(game)
    {
        // [MGSCREENS][C#] Inject screen configuration instead of hardcoding gameplay values.
        this.config = config;
        // [C#] Parse the configured clear color once at the screen boundary.
        clearColor = GameConfig.ParseColor(config.Gameplay.ClearColor);
    }

    public override void Initialize()
    {
        // [MGSCREENS] Create the player from its configured data record.
        player = new Player(config.Player);
        base.Initialize();

        // [MGCAMERA] Reference pattern: use a boxing adapter to preserve the virtual aspect ratio.
        BoxingViewportAdapter viewportAdapter = new BoxingViewportAdapter(
            Game.Window,
            GraphicsDevice,
            config.Gameplay.ViewWidth,
            config.Gameplay.ViewHeight);
        // [MGCAMERA] The orthographic camera transforms world coordinates during sprite drawing.
        camera = new OrthographicCamera(viewportAdapter);
    }

    public override void LoadContent()
    {
        // [CONTENT][MGANIM] Load the player atlas and animation data through the ContentManager.
        player.LoadContent(Content);
        base.LoadContent();
    }

    public override void Update(GameTime gameTime)
    {
        // [MGGAME] Gameplay hides the cursor while the game window is active.
        if (Game.IsActive)
        {
            Game.IsMouseVisible = false;
        }

        // [MGTIME] Convert elapsed time to seconds for frame-rate-independent camera smoothing.
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        // [MGANIM] Update player input, movement, and the current animation frame.
        player.Update(gameTime);

        // [MGCAMERA] Reference pattern: LookAt follows a world position.
        // Original smoothing: lerp by a clamped, configured amount instead of snapping.
        float t = MathHelper.Clamp(config.Gameplay.CameraSmoothing * dt, 0f, 1f);
        camera.LookAt(Vector2.Lerp(camera.Center, player.PlayerPosition, t));
    }

    public override void Draw(GameTime gameTime)
    {
        // [C#] Use the configured scene clear color rather than a hardcoded background.
        GraphicsDevice.Clear(clearColor);
        // [MGBATCH][MGCAMERA] Pass the camera matrix so world-space sprites render through the view.
        // [MGPIXEL] PointClamp keeps the scaled pixel art crisp instead of blurred.
        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.GetViewMatrix());
        // [MGANIM] Draw the player's current AnimatedSprite frame.
        player.Draw(Core.SpriteBatch);
        // [MGBATCH] End flushes the queued sprite draw calls.
        Core.SpriteBatch.End();
    }
}
