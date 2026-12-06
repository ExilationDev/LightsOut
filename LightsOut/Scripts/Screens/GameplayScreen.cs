using LightsOut.Scripts;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Screens;
using MonoGame.Extended.ViewportAdapters;
using MonoGameLibrary;
using LightsOut.Scripts.WorldGen;

namespace LightsOut.Scripts.Screens;

// Runs the player and camera using values from game.json.
public sealed class GameplayScreen : GameScreen
{
    private const int fixedWidth = 480;
    private const int fixedHeight = 270;
    private readonly GameConfig config;
    private readonly Color clearColor;
    private Player player;
    private OrthographicCamera camera;
    private WorldGeneration worldGeneration;

    // ScreenManager supplies the game instance and this screen's settings.
    public GameplayScreen(Game game, GameConfig config) : base(game)
    {
        this.config = config;
        clearColor = GameConfig.ParseColor(config.Gameplay.ClearColor);
    }

    // Creates the player and a viewport-sized camera.
    // Reference: https://docs.monogameextended.net/features/screen-management/
    public override void Initialize()
    {
        player = new Player(config.Player);
        worldGeneration = new WorldGeneration(config.Gameplay.WorldSeed);
        base.Initialize();

        var viewport = new BoxingViewportAdapter(
            Game.Window,
            GraphicsDevice,
            config.Gameplay.ViewWidth,
            config.Gameplay.ViewHeight);
        camera = new OrthographicCamera(viewport);
    }

    public override void LoadContent()
    {
        worldGeneration.LoadContent(Content);
        player.LoadContent(Content);
        player.PlayerPosition = worldGeneration.GetMainRoomCenterInPixels();
        base.LoadContent();
        camera.LookAt(SnapToHalfPixel(player.PlayerPosition));
    }

    // Updates keyboard movement and follows the player.
    public override void Update(GameTime gameTime)
    {
        if (Game.IsActive) Game.IsMouseVisible = false;

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        worldGeneration.Update(gameTime);
        player.Update(gameTime);

        float smoothing = MathHelper.Clamp(config.Gameplay.CameraSmoothing * elapsed, 0f, 1f);
        Vector2 smoothedCenter = Vector2.Lerp(camera.Center, player.PlayerPosition, smoothing);
        camera.LookAt(SnapToHalfPixel(smoothedCenter));
    }

    // Snap the camera and player draw positions to half-pixel increments.
    private static Vector2 SnapToHalfPixel(Vector2 position) => new(
        MathF.Round(position.X * 2f) * 0.5f,
        MathF.Round(position.Y * 2f) * 0.5f);

    // Draws gameplay with pixel-perfect filtering.
    public override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(clearColor);
        Core.SpriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            transformMatrix: camera.GetViewMatrix());
        worldGeneration.Draw(Core.SpriteBatch, camera);
        player.Draw(Core.SpriteBatch, SnapToHalfPixel(player.PlayerPosition));
        Core.SpriteBatch.End();
    }
}
