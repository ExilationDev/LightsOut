using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Screens;
using MonoGame.Extended.ViewportAdapters;
using MonoGameLibrary;

namespace LightsOut.Scripts.Screens;

public class GameplayScreen : GameScreen
{
    private readonly GameConfig config;
    private readonly Color clearColor;
    private Player player;
    private OrthographicCamera camera;

    public GameplayScreen(Game game, GameConfig config) : base(game)
    {
        this.config = config;
        clearColor = GameConfig.ParseColor(config.Gameplay.ClearColor);
    }

    public override void Initialize()
    {
        player = new Player(config.Player);
        base.Initialize();

        BoxingViewportAdapter viewportAdapter = new BoxingViewportAdapter(
            Game.Window,
            GraphicsDevice,
            config.Gameplay.ViewWidth,
            config.Gameplay.ViewHeight);
        camera = new OrthographicCamera(viewportAdapter);
    }

    public override void LoadContent()
    {
        player.LoadContent(Content);
        base.LoadContent();
    }

    public override void Update(GameTime gameTime)
    {
        if (Game.IsActive)
        {
            Game.IsMouseVisible = false;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        player.Update(gameTime);

        float t = MathHelper.Clamp(config.Gameplay.CameraSmoothing * dt, 0f, 1f);
        camera.LookAt(Vector2.Lerp(camera.Center, player.PlayerPosition, t));
    }

    public override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(clearColor);
        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.GetViewMatrix());
        player.Draw(Core.SpriteBatch);
        Core.SpriteBatch.End();
    }
}
