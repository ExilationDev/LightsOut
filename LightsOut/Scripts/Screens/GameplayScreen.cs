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
    private List<Entity> entities;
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
        worldGeneration = new WorldGeneration(worldSeed);
        dualGridTilemapRenderer = new GridRenderer(tileSize, new Vector2(-tileSize * 0.5f, -tileSize * 0.5f));

        world = new World();

        pathfindingGrid = new PathfindingGrid(worldGeneration.grid, tileSize);

        entities = new List<Entity>();

        physicsDebugRenderer = new PhysicsDebugRenderer(Core.GraphicsDevice);
        physicsDebugRenderer.Enabled = false;

        viewportAdapter = new BoxingViewportAdapter(Game.Window, GraphicsDevice, fixedWidth, fixedHeight);
        camera = new OrthographicCamera(new FixedViewportAdapter(GraphicsDevice, fixedWidth + 2, fixedHeight + 2));
    }

    // loads data to entity data object
    public override void LoadContent()
    {
        entityDataManager = new EntityDataManager(Content);
        renderTarget = new RenderTarget2D(GraphicsDevice, fixedWidth + 2, fixedHeight + 2);

        gameplayDebugUI = new GameplayDebugUI();
        gameplayDebugUI.AddToRoot();

        pauseMenu = new PauseMenu(Game, SaveAndQuit);
        previousKeys = Keyboard.GetState();

        // a loaded save continues where it stopped
        GameProgress saved = GameSession.Progress;
        LoadWorldLevel(saved?.Level ?? currentLevel);
        if (saved != null) RestoreProgress(saved);

        GameSession.Capture = TakeProgress;   // the pause menu's Save asks for this
    }

    public override void UnloadContent()
    {
        GameSession.Capture = null;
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
            UpdateDebugUI(gameTime);   // the debug menu stays open and keeps working while paused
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

        UpdateDebugUI(gameTime);

        if (pendingNextLevel)
        {
            pendingNextLevel = false;
            LoadWorldLevel(currentLevel + 1);
        }
    }

    // F1/F3 change the page, F5 shows or hides, F6 draws the colliders
    private void UpdateDebugUI(GameTime gameTime)
    {
        gameplayDebugUI.Update(GetViewScale());   // reads the keys and changes the page
        gameplayDebugUI.UpdateInfo(this, player, camera, world, worldGeneration, physicsDebugRenderer, gameTime);   // writes that page's info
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

    // pause menu: Save and Quit
    private void SaveAndQuit()
    {
        if (OnSaveAndQuit != null)
        {
            OnSaveAndQuit();
        }
    }

    // the portal calls this, Update loads the next level
    private void GoToNextLevel()
    {
        pendingNextLevel = true;
    }

    // how much the locked 480x270 view is scaled to fit the window (same scale the picture uses)
    private float GetViewScale()
    {
        float scaleByWidth = GraphicsDevice.PresentationParameters.BackBufferWidth / (float)fixedWidth;
        float scaleByHeight = GraphicsDevice.PresentationParameters.BackBufferHeight / (float)fixedHeight;

        return Math.Min(scaleByWidth, scaleByHeight);
    }

    private void SpawnEntitiesFromMarkers()
    {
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
                        Enemy enemy = new Enemy(world, pathfindingGrid, player);
                        enemy.enemyPhysicsController.Teleport(worldPos);
                        entities.Add(enemy);
                        break;

                    case DungeonTile.Portal:
                        Portal portal = new Portal(world);
                        portal.interactablePhysicsController.Teleport(worldPos);
                        portal.OnPortalActivated += GoToNextLevel;
                        entities.Add(portal);
                        break;
                }
            }
        }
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

    private void LoadWorldLevel(int level)
    {
        currentLevel = level;
        int levelSeed = GetLevelSeed(worldSeed, currentLevel);

        worldGeneration = new WorldGeneration(levelSeed);
        worldGeneration.LoadContent(Content);

        cavernsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Path, DungeonTile.Room);
        cavernsDualGridTilemap.LoadContent(Content, "sprites/data/tilesets/caverns_tileset");

        dungeonsDualGridTilemap = new DualGridTilemap(worldGeneration.grid, DungeonTile.Room);
        dungeonsDualGridTilemap.LoadContent(Content, "sprites/data/tilesets/dungeonV2_tileset");

        world = new World();
        collisionManager = new DungeonCollisionManager(world, worldGeneration.grid, tileSize);
        collisionManager.BuildAllChunks();

        pathfindingGrid = new PathfindingGrid(worldGeneration.grid, tileSize);

        if (player == null)
        {
            player = new Player(world, entities);
            player.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/jessiee", "idle_back"));
        }
        else
        {
            player.RebuildPhysics(world);
        }

        Vector2 spawnPos = new Vector2(worldGeneration.GetMainRoom().CenterX, worldGeneration.GetMainRoom().CenterY);
        player.playerPhysicsController.Teleport(spawnPos);
        cameraPos = spawnPos;

        entities.Clear();
        SpawnEntitiesFromMarkers();

        foreach (Entity entity in entities)
        {
            if (entity is Enemy enemy)
                enemy.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/squidspider", "idle_back"));
            else if (entity is Chest chest)
                chest.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/chest", "chest_close"));
            else if (entity is Portal portal)
                portal.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/portal", "door_idle"));
        }
    }

    // ---------------- save / load progress
    private GameProgress TakeProgress()
    {
        List<EntityProgress> enemies = new List<EntityProgress>();
        foreach (Enemy enemy in entities.OfType<Enemy>())
        {
            enemies.Add(enemy.GetProgress());
        }

        List<EntityProgress> chests = new List<EntityProgress>();
        foreach (Chest chest in entities.OfType<Chest>())
        {
            chests.Add(chest.GetProgress());
        }

        return new GameProgress
        {
            Level = currentLevel,
            Player = player.GetProgress(),
            Enemies = enemies,
            Chests = chests
        };
    }

    // the level is already rebuilt from the seed, put the player, enemies and chests back
    private void RestoreProgress(GameProgress saved)
    {
        if (saved.Player != null)
        {
            player.SetProgress(saved.Player);
            cameraPos = player.PlayerPosition;
        }

        RestoreAll(entities.OfType<Enemy>(), saved.Enemies);
        RestoreAll(entities.OfType<Chest>(), saved.Chests);
    }

    // entities spawn in the same order every time, so the saved list matches by position
    private static void RestoreAll(IEnumerable<Entity> spawned, List<EntityProgress> saved)
    {
        int index = 0;

        foreach (Entity entity in spawned)
        {
            if (index >= saved.Count)
            {
                break;
            }

            entity.SetProgress(saved[index]);
            index++;
        }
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
    public override int ViewportWidth
    {
        get { return VirtualWidth; }
    }

    public override int ViewportHeight
    {
        get { return VirtualHeight; }
    }

    public FixedViewportAdapter(GraphicsDevice graphicsDevice, int width, int height) : base(graphicsDevice)
    {
        VirtualWidth = width;
        VirtualHeight = height;
    }

    public override Matrix GetScaleMatrix()
    {
        return Matrix.Identity;
    }
}