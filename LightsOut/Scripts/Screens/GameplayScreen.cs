using System;
using System.Collections.Generic;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using LightsOut.Scripts.Debug;
using LightsOut.Scripts.DebugCode;
using LightsOut.Scripts.DualGridSystem;
using LightsOut.Scripts.Effects;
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

// this script alone is a pain in my ass
public sealed class GameplayScreen : GameScreen
{
    private const int fixedWidth = 480;
    private const int fixedHeight = 270;

    private World world;

    private EntityDataManager entityDataManager;
    private Player player;
    private List<Entity> entities; // for some reason this doesn't include the player but eh whatever
    private PathfindingGrid pathfindingGrid;

    // camera go brr
    private OrthographicCamera camera;
    private CameraShake cameraShake;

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

    // that's a shit ton of renderers
    WorldGeneration worldGeneration;
    GridRenderer worldGenerationRenderer; // unused because there's already the dual grid system
    DualGridTilemap cavernsDualGridTilemap;
    DualGridTilemap dungeonsDualGridTilemap;
    GridRenderer dualGridTilemapRenderer;
    DungeonCollisionManager collisionManager;

    /* UI */
    GameplayUI gameplayUI;

    /* DEBUG */
    PhysicsDebugRenderer physicsDebugRenderer;
    GameplayDebugUI gameplayDebugUI;

    public GameplayScreen(Game game) : base(game) {}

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
        cameraShake = new CameraShake();
    }

    public override void LoadContent()
    {
        entityDataManager = new EntityDataManager(Content);
        renderTarget = new RenderTarget2D(GraphicsDevice, fixedWidth + 2, fixedHeight + 2);

        // TODO: work pls
        gameplayUI = new GameplayUI();
        gameplayUI.AddToRoot();

        gameplayDebugUI = new GameplayDebugUI();
        gameplayDebugUI.AddToRoot();

        pauseMenu = new PauseMenu(Game, () => OnSaveAndQuit?.Invoke());
        previousKeys = Keyboard.GetState();

        LoadWorldLevel(currentLevel);
    }

    // what the heck does this even do
    public override void UnloadContent()
    {
        pauseMenu?.Close();
        gameplayUI?.RemoveFromRoot();
        gameplayDebugUI?.RemoveFromRoot();
    }

    // don't mind the PerfStats, they are just there to display in the debug ui of the gameplay screen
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

        PerfStats.Ai.Begin();
        // update entities lol
        player.Update(gameTime);
        foreach (Entity entity in entities)
        {
            entity.Update(gameTime);
        }
        PerfStats.Ai.End();

        world.Step(dt);

        PerfStats.Physics.Begin();
        // now update their physics and stuff necessary after a frame update
        player.PostPhysicsUpdate(gameTime);
        foreach (Entity entity in entities)
        {
            entity.PostPhysicsUpdate(gameTime);
        }
        PerfStats.Physics.End();

        PerfStats.Bodies = world.BodyList.Count;
        PerfStats.Contacts = world.ContactCount;

        PerfStats.EndUpdate();

        float t = 1f - MathF.Exp(-10f * dt); // amount w/ delta time
        if (player.IsDead)
        {
            camera.Zoom = MathHelper.Lerp(camera.Zoom, 2.5f, t * 0.65f);
        }
        cameraShake.Update(dt);
        cameraPos = Vector2.Lerp(cameraPos, player.PlayerPosition, t);

        Vector2 roundedPos = new Vector2(
            MathF.Round(cameraPos.X),
            MathF.Round(cameraPos.Y)
        );

        subpixelOffset = cameraPos - roundedPos;

        camera.LookAt(roundedPos + cameraShake.Offset);
        // Debug.WriteLine(camera.Position);
        // Debug.WriteLine(player.PlayerPosition);

        gameplayUI.Update();

        gameplayDebugUI.Update();
        gameplayDebugUI.UpdateInfo(this, player, camera, world, worldGeneration, physicsDebugRenderer, gameTime);

        if (pendingNextLevel)
        {
            pendingNextLevel = false;
            LoadWorldLevel(currentLevel + 1);
        }
    }

    public override void Draw(GameTime gameTime)
    {
        // draw shit in the screen
        // mr obvious
        PerfStats.Draw.Begin();
        GraphicsDevice.SetRenderTarget(renderTarget);
        GraphicsDevice.Clear(Color.Black);

        Matrix shakenView = Matrix.CreateTranslation(-cameraShake.Offset.X, -cameraShake.Offset.Y, 0f) * camera.GetViewMatrix();
        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: shakenView);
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
        PerfStats.Draw.End();

        PerfStats.EndDraw();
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
                        portal.OnPortalActivated += () => pendingNextLevel = true;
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
            player.Damaged += () => {
                if (!player.IsDead) cameraShake.AddTrauma(0.65f);
            };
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

    private Matrix GetSmoothEntityMatrix(float scale)
    {
        return
            Matrix.CreateTranslation(-cameraShake.Offset.X, -cameraShake.Offset.Y, 0f) *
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

// WORK PLEASE I'M GOING TO CRY
// BE LIKE YOUR BROTHER GameplayDebugUI
public class GameplayUI : Panel
{
    StackPanel panel;
    Label title;
    Label navigator;
    Label info;
    TextRuntime textRuntime;

    public GameplayUI()
    {
        Dock(Gum.Wireframe.Dock.Fill);

        panel = new StackPanel();
        panel.X = 32;
        panel.Y = 32;
        panel.Width = -48;
        panel.Height = -48;

        title = new Label
        {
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

    }
}
