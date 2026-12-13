using System;
using System.Collections.Generic;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using LightsOut.Scripts.Debug;
using LightsOut.Scripts.DualGridSystem;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Pathfinding;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.Renderers;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGame.Extended.ViewportAdapters;
using MonoGameLibrary;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Screens;

public sealed class GameplayScreen : GameScreen
{
    private const int fixedWidth = 480;
    private const int fixedHeight = 270;

    private World world;

    private EntityDataManager entityDataManager;
    private Player player;
    private Enemy[] enemies = new Enemy[1];
    private Chest[] chests = new Chest[1];
    private PathfindingGrid pathfindingGrid;

    private OrthographicCamera camera;

    private BoxingViewportAdapter viewportAdapter;
    private RenderTarget2D renderTarget;
    private Vector2 cameraPos;
    private Vector2 subpixelOffset;

    public int worldSeed = 0;
    const int tileSize = 16;
    WorldGeneration worldGeneration;
    GridRenderer worldGenerationRenderer;
    DualGridTilemap cavernsDualGridTilemap;
    DualGridTilemap dungeonsDualGridTilemap;
    GridRenderer dualGridTilemapRenderer;
    DungeonCollisionManager collisionManager;

    /* DEBUG */
    PhysicsDebugRenderer physicsDebugRenderer;
    GameplayDebugUI gameplayDebugUI;

    public GameplayScreen(Game game) : base(game) {}

    public override void Initialize()
    {
        worldGeneration = new WorldGeneration(worldSeed);

        // worldGenerationRenderer = new GridRenderer(tileSize, Vector2.Zero);
        cavernsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Path, DungeonTile.Room);
        dungeonsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Room);
        dualGridTilemapRenderer = new GridRenderer(tileSize, new Vector2(-tileSize * 0.5f, -tileSize * 0.5f));

        world = new World();
        List<Entity> interactableEntities = new List<Entity>();  
        for (int i = 0; i < chests.Length; i++)
        {
            chests[i] = new Chest(world);
            interactableEntities.Add(chests[i]);
        }

        pathfindingGrid = new PathfindingGrid(worldGeneration.grid, tileSize);
        for (int i = 0; i < enemies.Length; i++)
        {
            enemies[i] = new Enemy(world, pathfindingGrid);
        }

        player = new Player(world, interactableEntities);

        collisionManager = new DungeonCollisionManager(world, worldGeneration.grid, tileSize);
        collisionManager.BuildAllChunks();
        
        physicsDebugRenderer = new PhysicsDebugRenderer(Core.GraphicsDevice);
        physicsDebugRenderer.Enabled = false;

        viewportAdapter = new BoxingViewportAdapter(Game.Window, GraphicsDevice, fixedWidth, fixedHeight);
        camera = new OrthographicCamera(new FixedViewportAdapter(GraphicsDevice, fixedWidth + 2, fixedHeight + 2));
    }

    public override void LoadContent()
    {
        entityDataManager = new EntityDataManager(Content);
        player.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/jessiee", "idle_back"));

        foreach (Chest chest in chests)
        {
            chest.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/chest", "chest_close"));
            chest.interactablePhysicsController.Teleport(new Vector2(worldGeneration.GetMainRoom().CenterX + 1, worldGeneration.GetMainRoom().CenterY + 1));
        }

        foreach (Enemy enemy in enemies)
        {
            enemy.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/squidspider", "idle_back"));
            enemy.enemyPhysicsController.Teleport(new Vector2(worldGeneration.GetMainRoom().CenterX, worldGeneration.GetMainRoom().CenterY));
        }

        worldGeneration.LoadContent(Content);
        cavernsDualGridTilemap.LoadContent(Content, "sprites/data/tilesets/caverns_tileset");
        dungeonsDualGridTilemap.LoadContent(Content, "sprites/data/tilesets/dungeonV2_tileset");
        player.playerPhysicsController.Teleport(new Vector2(worldGeneration.GetMainRoom().CenterX, worldGeneration.GetMainRoom().CenterY));

        renderTarget = new RenderTarget2D(GraphicsDevice, fixedWidth + 2, fixedHeight + 2);

        gameplayDebugUI = new GameplayDebugUI();
        gameplayDebugUI.AddToRoot();
    }

    public override void UnloadContent()
    {
        gameplayDebugUI?.RemoveFromRoot();
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds; // delta time

        player.Update(gameTime);
        foreach (Enemy enemy in enemies)
        {
            enemy.Update(gameTime);
        }

        world.Step(dt);

        player.PostPhysicsUpdate(gameTime);
        foreach (Chest chest in chests) chest.PostPhysicsUpdate(gameTime);
        foreach (Enemy enemy in enemies)
        {
            enemy.Target = player;
            enemy.PostPhysicsUpdate(gameTime);
        }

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

        gameplayDebugUI.Update();
        gameplayDebugUI.UpdateInfo(player, camera, world, worldGeneration, physicsDebugRenderer, gameTime);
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
        FpsCounter.Update(gameTime);
        Core.SpriteBatch.End();

        Matrix entityMatrix = GetSmoothEntityMatrix(scale);
        Core.SpriteBatch.Begin(sortMode: SpriteSortMode.FrontToBack, samplerState: SamplerState.PointClamp, transformMatrix: entityMatrix);
        {
            player.Draw(Core.SpriteBatch);
            foreach (Chest chest in chests)
            {
                chest.Draw(Core.SpriteBatch);
            }
            foreach (Enemy enemy in enemies)
            {
                enemy.Draw(Core.SpriteBatch);
            }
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

public class GameplayDebugUI : Panel
{
    public enum DebugNavigatorState
    {
        Player,
        Camera,
        World,
        Colliders,
        Entities,
        Game
    }

    private DebugNavigatorState debugNavigatorState;
    KeyboardStateExtended keyboardState;

    StackPanel panel;
    Label title;
    Label navigator;
    Label info;
    TextRuntime textRuntime;

    string navigatorString;

    public GameplayDebugUI()
    {
        Dock(Gum.Wireframe.Dock.Fill);

        panel = new StackPanel();
        panel.X = 32;
        panel.Y = 32;
        panel.Width = -48;
        panel.Height = -48;

        title = new Label{
            Text = "========== DEBUG MODE (press F5 to disable) ==========\n",
        };
        textRuntime = (TextRuntime)title.TextComponent;
        textRuntime.UseCustomFont = true;
        textRuntime.CustomFontFile = "fonts/jersey_10.fnt";
        textRuntime.FontScale = 2f;
        panel.AddChild(title);

        navigator = new Label();
        textRuntime = (TextRuntime)navigator.TextComponent;
        textRuntime.UseCustomFont = true;
        textRuntime.CustomFontFile = "fonts/jersey_10.fnt";
        textRuntime.FontScale = 2f;
        panel.AddChild(navigator);
        UpdateNavigator();

        info = new Label();
        textRuntime = (TextRuntime)info.TextComponent;
        textRuntime.UseCustomFont = true;
        textRuntime.CustomFontFile = "fonts/jersey_10.fnt";
        textRuntime.FontScale = 2f;
        panel.AddChild(info);

        AddChild(panel);
        IsVisible = false;
    }

    public void Update()
    {
        keyboardState = Game1.KeyboardStateExtended;

        if (keyboardState.WasKeyPressed(Keys.F1))
        {
            debugNavigatorState--;
            if (debugNavigatorState < DebugNavigatorState.Player) debugNavigatorState = DebugNavigatorState.Game;
            UpdateNavigator();
        }
        if (keyboardState.WasKeyPressed(Keys.F3))
        {
            debugNavigatorState++;
            if (debugNavigatorState > DebugNavigatorState.Game) debugNavigatorState = DebugNavigatorState.Player;
            UpdateNavigator();
        }

        if (keyboardState.WasKeyPressed(Keys.F5)) IsVisible = !IsVisible;
    }

    public void UpdateNavigator()
    {
        navigatorString = $"""
           {((int)debugNavigatorState == 0 ? "-> " : "")}Player |{((int)debugNavigatorState == 1 ? " ->" : "")} Camera |{((int)debugNavigatorState == 2 ? " ->" : "")} World |{((int)debugNavigatorState == 3 ? " ->" : "")} Colliders |{((int)debugNavigatorState == 4 ? " ->" : "")} Entities |{((int)debugNavigatorState == 5 ? " ->" : "")} Game
           <(F1) {debugNavigatorState.ToString()} (F3)>
           """;
        navigator.Text = navigatorString;
    }

    public void UpdateInfo(Player player, OrthographicCamera camera, World world, WorldGeneration worldGeneration, PhysicsDebugRenderer physicsDebugRenderer, GameTime gameTime)
    {
        Vector2 roundedPos = new Vector2(
            MathF.Round(camera.Position.X),
            MathF.Round(camera.Position.Y)
        );

        Vector2 subpixelOffset = camera.Position - roundedPos;

        if (keyboardState.WasKeyPressed(Keys.F6)) physicsDebugRenderer.Enabled = !physicsDebugRenderer.Enabled;

        info.Text = debugNavigatorState switch {
            DebugNavigatorState.Player => $"""
            PlayerSpeed: {player.PlayerSpeed}
            PlayerPosition: {player.PlayerPosition}
            PlayerVelocity: {player.PlayerVelocity}
            InputMovement: {player.InputMovement}
            PreviousMovement: {player.PreviousMovement}
            AnimationState: {player.AnimationState}
            """,
            DebugNavigatorState.Camera => $"""
            CameraPosition: {camera.Position}
            CameraZoom: {camera.Zoom}
            CameraBoundView: {camera.BoundingRectangle}
            SubpixelOffsetInterval: {new Vector2(
                -(1f + subpixelOffset.X * camera.Zoom) * Core.GraphicsDevice.Viewport.Width / camera.BoundingRectangle.Width - 2,
                -(1f + subpixelOffset.Y * camera.Zoom) * Core.GraphicsDevice.Viewport.Width / camera.BoundingRectangle.Width - 2
            )}
            """,
            DebugNavigatorState.World => $"""
            TileSize: {worldGeneration.TileSize}
            WorldSeed: {worldGeneration.currentSeed}
            WorldSize: {new Vector2(worldGeneration.Width * worldGeneration.TileSize, worldGeneration.Height * worldGeneration.TileSize)}
            RoomCount: {worldGeneration.RoomCount}
            CandidateRoomCount: {worldGeneration.CandidateRoomCount}
            MainRoom: {new Vector2(worldGeneration.GetMainRoom().CenterX * worldGeneration.TileSize, worldGeneration.GetMainRoom().CenterY * worldGeneration.TileSize)}
            """,
            DebugNavigatorState.Colliders => $"""
            DrawColliderGizmos: {physicsDebugRenderer.Enabled} (press F6 to enable/disable)
            ContactCount: {world.ContactCount}
            ProxyCount: {world.ProxyCount}
            """,
            DebugNavigatorState.Game => $"""
            FPS: {FpsCounter.CurrentFps}
            GameResolution: {Core.GraphicsDevice.Viewport.Width} X {Core.GraphicsDevice.Viewport.Height}
            DisplayResolution: {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width} X {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}
            ActiveGPU: {Core.GraphicsDevice.Adapter.Description}
            """,
            _ => "Nothing to see here, unfortunately"
        };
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
