using System;
using LightsOut.Scripts.DualGridSystem;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.Renderers;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Screens;
using MonoGame.Extended.ViewportAdapters;
using MonoGameLibrary;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Screens;

public class GameplayScreen : GameScreen
{
    private const int fixedWidth = 480;
    private const int fixedHeight = 270;

    private World world;
    private Player player;
    private OrthographicCamera camera;

    private BoxingViewportAdapter viewportAdapter;
    private RenderTarget2D renderTarget;
    private Vector2 cameraPos;
    private Vector2 subpixelOffset;

    const int tileSize = 16;
    WorldGeneration worldGeneration;
    GridRenderer worldGenerationRenderer;
    DualGridTilemap cavernsDualGridTilemap;
    DualGridTilemap dungeonsDualGridTilemap;
    GridRenderer dualGridTilemapRenderer;
    DungeonCollisionManager collisionManager;
    PhysicsDebugRenderer physicsDebugRenderer;

    public GameplayScreen(Game game) : base(game) {}

    public override void Initialize()
    {
        world = new World();
        player = new Player(world);
        worldGeneration = new WorldGeneration(0);
        // worldGenerationRenderer = new GridRenderer(tileSize, Vector2.Zero);
        cavernsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Path, DungeonTile.Room);
        dungeonsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Room);
        dualGridTilemapRenderer = new GridRenderer(tileSize, new Vector2(-tileSize * 0.5f, -tileSize * 0.5f));
        collisionManager = new DungeonCollisionManager(world, worldGeneration.grid, tileSize);
        collisionManager.BuildAllChunks();
        physicsDebugRenderer = new PhysicsDebugRenderer(Core.GraphicsDevice);

        viewportAdapter = new BoxingViewportAdapter(Game.Window, GraphicsDevice, fixedWidth, fixedHeight);
        camera = new OrthographicCamera(new FixedViewportAdapter(GraphicsDevice, fixedWidth + 2, fixedHeight + 2));
    }

    public override void LoadContent()
    {
        player.LoadContent(Content);
        worldGeneration.LoadContent(Content);
        cavernsDualGridTilemap.LoadContent(Content, "sprites/data/caverns_tileset");
        dungeonsDualGridTilemap.LoadContent(Content, "sprites/data/dungeonV2_tileset");
        player.playerPhysicsController.Teleport(new Vector2(worldGeneration.GetMainRoom().CenterX, worldGeneration.GetMainRoom().CenterY));

        renderTarget = new RenderTarget2D(GraphicsDevice, fixedWidth + 2, fixedHeight + 2);
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds; // delta time

        player.Update(gameTime);
        world.Step(dt);
        player.PostPhysicsUpdate(gameTime);

        float t = 1f - MathF.Exp(-10f * dt); // amount w/ delta time

        cameraPos = Vector2.Lerp(cameraPos, player.PlayerPosition, t);

        Vector2 roundedPos = new Vector2(
            MathF.Round(cameraPos.X),
            MathF.Round(cameraPos.Y)
        );

        subpixelOffset = cameraPos - roundedPos;
        
        camera.LookAt(roundedPos);
        // Debug.WriteLine(camera.Position);
        // Debug.WriteLine(player.PlayerPosition);
    }

    public override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(renderTarget);
        GraphicsDevice.Clear(Color.CornflowerBlue);

        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.GetViewMatrix());
        {
            // worldGenerationRenderer.Draw(Core.SpriteBatch, worldGeneration, camera);
            dualGridTilemapRenderer.Draw(Core.SpriteBatch, cavernsDualGridTilemap, camera);
            dualGridTilemapRenderer.Draw(Core.SpriteBatch, dungeonsDualGridTilemap, camera);
            // worldGeneration.Draw(Core.SpriteBatch, camera);
            // player.Draw(Core.SpriteBatch);
        }
        Core.SpriteBatch.End();

        GraphicsDevice.SetRenderTarget(null);
        viewportAdapter.Reset();
        GraphicsDevice.Clear(Color.Black);

        float scale = (float)GraphicsDevice.Viewport.Width / fixedWidth;

        Vector2 drawPos = new Vector2(
            -(1f + subpixelOffset.X * camera.Zoom) * scale,
            -(1f + subpixelOffset.Y * camera.Zoom) * scale
        );

        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        Core.SpriteBatch.Draw(
            renderTarget,
            drawPos,
            null,
            Color.White,
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            0f
        );
        Core.SpriteBatch.End();

        Matrix entityMatrix = GetSmoothEntityMatrix(scale);
        Core.SpriteBatch.Begin(sortMode: SpriteSortMode.Deferred, samplerState: SamplerState.PointClamp, transformMatrix: entityMatrix);
        {
            player.Draw(Core.SpriteBatch);
            physicsDebugRenderer.Draw(Core.SpriteBatch, world, 1f);
        }
        Core.SpriteBatch.End();
    }

    private void LoadWorldLevel(int level)
    {
        throw new NotImplementedException();
    }

    private Matrix GetSmoothEntityMatrix(float scale)
    {
        return
            Matrix.CreateTranslation(-cameraPos.X, -cameraPos.Y, 0f) *
            Matrix.CreateScale(camera.Zoom * scale, camera.Zoom * scale, 1f) *
            Matrix.CreateTranslation(
                (fixedWidth * 0.5f) * scale,
                (fixedHeight * 0.5f) * scale,
                0f
            );
    }
}

public class FixedViewportAdapter : ViewportAdapter
{
    public override int VirtualWidth { get; }
    public override int VirtualHeight { get; }
    public override int ViewportWidth => VirtualWidth;
    public override int ViewportHeight => VirtualHeight;

    public FixedViewportAdapter(GraphicsDevice graphicsDevice, int width, int height) : base(graphicsDevice)
    {
        VirtualWidth = width;
        VirtualHeight = height;
    }

    public override Matrix GetScaleMatrix() => Matrix.Identity;
}
