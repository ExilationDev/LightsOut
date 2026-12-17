using System;
using System.Collections.Generic;
using System.Linq;
using Gum.Forms.Controls;
using LightsOut.Scripts.Debug;
using LightsOut.Scripts.DualGridSystem;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Pathfinding;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.Renderers;
using LightsOut.Scripts.Screens.File_menu;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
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
    private List<Entity> entities = new(); // made here so loading can start before Initialize
    private bool loaded;                     // true once LoadSteps finished
    private PathfindingGrid pathfindingGrid;

    private OrthographicCamera camera;

    private BoxingViewportAdapter viewportAdapter;
    private RenderTarget2D renderTarget;
    private Vector2 cameraPos;
    private Vector2 subpixelOffset;

    public int currentLevel = 1;
    public int worldSeed = 0;
    bool pendingNextLevel = false;

    private PauseMenu pauseMenu;
    public Action OnSaveAndQuit;
    private KeyboardState previousKeys;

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

    public GameplayScreen(Game game) : base(game) { }

    // will generate new map whenever a user initiates a new game or proceeds to next level
    public override void Initialize()
    {
        dualGridTilemapRenderer = new GridRenderer(tileSize, new Vector2(-tileSize * 0.5f, -tileSize * 0.5f));

        physicsDebugRenderer = new PhysicsDebugRenderer(Core.GraphicsDevice);
        physicsDebugRenderer.Enabled = false;

        viewportAdapter = new BoxingViewportAdapter(Game.Window, GraphicsDevice, fixedWidth, fixedHeight);
        camera = new OrthographicCamera(new FixedViewportAdapter(GraphicsDevice, fixedWidth + 2, fixedHeight + 2));
    }

    // the loading screen already ran LoadSteps, so this is quick. Without it, load everything here
    public override void LoadContent()
    {
        if (!loaded) foreach (float _ in LoadSteps()) { }

        gameplayDebugUI.AddToRoot();
        previousKeys = Keyboard.GetState();
    }

    // all the heavy loading in small steps. Each yield is a moment for the loading bar to draw
    public IEnumerable<float> LoadSteps()
    {
        entityDataManager = new EntityDataManager(Content);
        renderTarget = new RenderTarget2D(GraphicsDevice, fixedWidth + 2, fixedHeight + 2);
        gameplayDebugUI = new GameplayDebugUI();
        pauseMenu = new PauseMenu(Game, SaveAndQuit);
        yield return 0.1f;

        foreach (float progress in LoadLevelSteps(currentLevel, GameSession.Progress))
            yield return 0.1f + progress * 0.9f;

        loaded = true;
    }

    public override void UnloadContent()
    {
        pauseMenu?.Close();
        gameplayDebugUI?.RemoveFromRoot();
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds; // delta time

        KeyboardState keys = Keyboard.GetState();
        bool pausePressed = keys.IsKeyDown(Keys.Escape) && previousKeys.IsKeyUp(Keys.Escape);
        previousKeys = keys;

        if (pausePressed)
        {
            if (pauseMenu.IsOpen) pauseMenu.Close();
            else pauseMenu.Open();
        }

        if (pauseMenu.IsOpen)
        {
            pauseMenu.Update(dt);
            return;
        }

        player.Update(gameTime);
        foreach (Entity entity in entities)
        {
            entity.Update(gameTime);
        }

        world.Step(dt);

        player.PostPhysicsUpdate(gameTime);
        foreach (Entity entity in entities)
        {
            entity.PostPhysicsUpdate(gameTime);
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
        gameplayDebugUI.UpdateInfo(this, player, camera, world, worldGeneration, physicsDebugRenderer, gameTime);

        if (pendingNextLevel)
        {
            pendingNextLevel = false;
            LoadWorldLevel(currentLevel + 1, null); // new level starts at its spawn
        }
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

            foreach (Entity entity in entities)
            {
                entity.Draw(Core.SpriteBatch);
            }
            physicsDebugRenderer.Draw(Core.SpriteBatch, world, 1f);
        }
        Core.SpriteBatch.End();
    }

    private void SpawnEntitiesFromMarkers(GameProgress saved)
    {
        List<Vector2> enemySpots = new();
        int width = worldGeneration.entityMarkers.Width;
        int height = worldGeneration.entityMarkers.Height;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector2 worldPos = new Vector2(x, y);

                switch (worldGeneration.entityMarkers.GetTile(x, y))
                {
                    case DungeonTile.Chest:
                        Chest chest = new Chest(world);
                        chest.interactablePhysicsController.Teleport(worldPos);
                        entities.Add(chest);
                        break;

                    case DungeonTile.Enemy:
                        enemySpots.Add(worldPos);
                        break;

                    case DungeonTile.Portal:
                        Portal portal = new Portal(world);
                        portal.interactablePhysicsController.Teleport(worldPos);
                        portal.OnPortalActivated += () => pendingNextLevel = true;
                        entities.Add(portal);
                        break;
                }
            }
        }

        // saved level: the saved enemies (dead ones are missing), else the generated ones
        if (saved?.EnemySpots != null) enemySpots = saved.EnemySpots.Select(spot => spot.ToSim()).ToList();
        foreach (Vector2 spot in enemySpots) AddEnemy(spot);
    }

    private void AddEnemy(Vector2 spot)
    {
        Enemy enemy = new Enemy(world, pathfindingGrid, player);
        enemy.enemyPhysicsController.Teleport(spot);
        entities.Add(enemy);
    }

    private int GetLevelSeed(int masterSeed, int level)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + masterSeed;
            hash = hash * 31 + level;
            hash ^= hash >> 16;
            hash *= unchecked((int)0x85ebca6b);
            hash ^= hash >> 13;
            return hash;
        }
    }

    // Save and Quit from the pause menu: take a picture of the run, write it, leave
    private void SaveAndQuit()
    {
        GameSession.Progress = GameProgress.Capture(currentLevel, player, entities);
        GameSession.SaveNow();
        OnSaveAndQuit?.Invoke();
    }

    // saved = the progress to restore (null for a brand new level)
    // for the next level (portal): everything at once
    private void LoadWorldLevel(int level, GameProgress saved)
    {
        foreach (float _ in LoadLevelSteps(level, saved)) { }
    }

    // builds one level, the yields give the progress 0..1
    private IEnumerable<float> LoadLevelSteps(int level, GameProgress saved)
    {
        currentLevel = level;
        GameSession.Progress = new GameProgress { Level = level }; // fresh until the next save
        int levelSeed = GetLevelSeed(worldSeed, currentLevel);

        worldGeneration = new WorldGeneration(levelSeed);
        worldGeneration.LoadContent(Content);
        yield return 0.3f;

        cavernsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Path, DungeonTile.Room);
        cavernsDualGridTilemap.LoadContent(Content, "sprites/data/tilesets/caverns_tileset");

        dungeonsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Room);
        dungeonsDualGridTilemap.LoadContent(Content, "sprites/data/tilesets/dungeonV2_tileset");
        yield return 0.6f;

        world = new World();
        collisionManager = new DungeonCollisionManager(world, worldGeneration.grid, tileSize);
        collisionManager.BuildAllChunks();

        pathfindingGrid = new PathfindingGrid(worldGeneration.grid, tileSize);
        yield return 0.8f;

        if (player == null)
        {
            player = new Player(world, entities);
            player.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/jessiee", "idle_back"));
        }
        else
        {
            player.RebuildPhysics(world);
        }

        Vector2 spawnPos = saved?.PlayerSpot?.ToSim() ?? new Vector2(worldGeneration.GetMainRoom().CenterX, worldGeneration.GetMainRoom().CenterY);
        player.playerPhysicsController.Teleport(spawnPos);
        cameraPos = PhysicsScale.ToDisplay(spawnPos); // camera is in pixels

        entities.Clear();
        SpawnEntitiesFromMarkers(saved);

        foreach (Entity entity in entities)
        {
            if (entity is Enemy enemy)
                enemy.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/squidspider", "idle_back"));
            else if (entity is Chest chest)
                chest.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/chest", "chest_close"));
            else if (entity is Portal portal)
                portal.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/portal", "door_idle"));
        }
        yield return 1f;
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