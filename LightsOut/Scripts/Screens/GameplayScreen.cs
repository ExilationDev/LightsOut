using System;
using System.Collections.Generic;
using System.Linq;
using LightsOut.Scripts.Debug;
using LightsOut.Scripts.DebugCode;
using LightsOut.Scripts.DualGridSystem;
using LightsOut.Scripts.Effects;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Pathfinding;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.Renderers;
using LightsOut.Scripts.Screens.File_menu;
using LightsOut.Scripts.Sound;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Screens;
using MonoGame.Extended.ViewportAdapters;
using MonoGameLibrary;
using nkast.Aether.Physics2D.Dynamics;
using RenderingLibrary;
using Gum;
using Gum.Forms.Controls;
using LightsOut.Scripts.Gameplay.UI;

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
    private SoundManager soundManager;

    // camera go brr
    private OrthographicCamera camera;
    private CameraShake cameraShake;
    private float hitstopTimer;

    private MouseState previousMouse;
    private BoxingViewportAdapter viewportAdapter;
    private RenderTarget2D renderTarget;
    private Vector2 cameraPos;
    private Vector2 subpixelOffset;

    public int currentLevel = 1;
    public int worldSeed = 0;
    bool pendingNextLevel = false;

    private PauseMenu pauseMenu;
    private float oldZoom;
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

    public GameplayScreen(Game game) : base(game) { }

    // don't mind the PerfStats, they are just there to display in the debug ui of the gameplay screen
    public override void Update(GameTime gameTime)
    {
        Game.IsMouseVisible = true;
        soundManager.MasterVolume = GameSession.SfxVolume;
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds; // delta time

        KeyboardState keys = Keyboard.GetState();
        bool pausePressed = keys.IsKeyDown(Keys.Escape) && previousKeys.IsKeyUp(Keys.Escape);
        previousKeys = keys;

        if (pausePressed)
        {
            if (pauseMenu.IsOpen) pauseMenu.Close();
            else pauseMenu.Open();
        }

        gameplayUI.IsVisible = !pauseMenu.IsOpen;

        MouseState mouse = Mouse.GetState();
        bool attackPressed = mouse.LeftButton == ButtonState.Pressed
                             && previousMouse.LeftButton == ButtonState.Released;
        previousMouse = mouse;

        if (pauseMenu.IsOpen)
        {
            pauseMenu.Update(dt);
            UpdateDebugUI(gameTime);
            return;
        }

        if (hitstopTimer > 0f)
        {
            hitstopTimer = MathF.Max(0f, hitstopTimer - dt);
        }
        else
        {
            PerfStats.Ai.Begin();
            player.Update(gameTime);
            if (attackPressed && player.TryAttack(GetMouseWorldPosition(mouse)))
            {
                soundManager.Play(SfxId.PlayerSwing, volume: 0.6f, pitchVariance: 0.1f);
            }
            foreach (Entity entity in entities)
            {
                entity.Update(gameTime);
            }
            PerfStats.Ai.End();

            world.Step(dt);

            PerfStats.Physics.Begin();
            player.PostPhysicsUpdate(gameTime);
            foreach (Entity entity in entities)
            {
                entity.PostPhysicsUpdate(gameTime);
            }
            PerfStats.Physics.End();

            PerfStats.Bodies = world.BodyList.Count;
            PerfStats.Contacts = world.ContactCount;
        }

        if (hitstopTimer <= 0f)
        {
            RemoveDestroyedEntities();
        }

        PerfStats.EndUpdate();

        UpdateCamera(dt);
        SetUIZoom(GetViewScale());
        UpdateHud();

        UpdateDebugUI(gameTime);

        if (pendingNextLevel)
        {
            pendingNextLevel = false;
            LoadWorldLevel(currentLevel + 1);
        }
    }

    // Keep the debug HUD scaled to the game view while paused or running.
    private void UpdateDebugUI(GameTime gameTime)
    {
        gameplayDebugUI.Update(GetViewScale());
        gameplayDebugUI.UpdateInfo(this, player, camera, world, worldGeneration, physicsDebugRenderer, gameTime);
    }

    private void UpdateHud()
    {
        float xpGoal = 100 + 50 * player.PlayerLevel;
        if (player.PlayerXP >= xpGoal)
        {
            soundManager.Play(SfxId.LevelUp);
            player.PlayerLevel++;
            player.PlayerXP -= xpGoal;
            player.MaxHealth = player.MaxHealth + 15;
            player.PlayerHealth = player.MaxHealth;
        }

        gameplayUI.SetHealth(player.PlayerHealth, player.MaxHealth);
        gameplayUI.SetXp(player.PlayerXP, xpGoal);
        gameplayUI.Update();
    }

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
        previousMouse = Mouse.GetState();
        viewportAdapter.Reset();
        oldZoom = SystemManagers.Default.Renderer.Camera.Zoom;

        entityDataManager = new EntityDataManager(Content);
        renderTarget = new RenderTarget2D(GraphicsDevice, fixedWidth + 2, fixedHeight + 2);

        // TODO: work pls
        gameplayUI = new GameplayUI();
        gameplayUI.AddToRoot();

        gameplayDebugUI = new GameplayDebugUI();
        gameplayDebugUI.AddToRoot();

        pauseMenu = new PauseMenu(Game, SaveAndQuit);
        previousKeys = Keyboard.GetState();

        GameProgress saved = GameSession.Progress;
        LoadWorldLevel(saved?.Level ?? currentLevel);
        if (saved != null) RestoreProgress(saved);
        GameSession.Capture = TakeProgress;
        soundManager = new SoundManager();
        soundManager.Load(Content, SfxId.PlayerSwing, "sfx/SwordSwing");
        soundManager.Load(Content, SfxId.PlayerHurt, "sfx/PlayerHurt");
        soundManager.Load(Content, SfxId.EnemyHit, "sfx/PlayerHit");
        soundManager.Load(Content, SfxId.LevelUp, "sfx/PowerUp");
        soundManager.Load(Content, SfxId.PlayerDeath, "sfx/PlayerDeath");
    }

    // what the heck does this even do
    public override void UnloadContent()
    {
        GameSession.Capture = null;
        pauseMenu?.Close();
        SetUIZoom(oldZoom);
        gameplayUI?.RemoveFromRoot();
        gameplayDebugUI?.RemoveFromRoot();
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

    private float GetViewScale()
    {
        float scaleByWidth = GraphicsDevice.PresentationParameters.BackBufferWidth / (float)fixedWidth;
        float scaleByHeight = GraphicsDevice.PresentationParameters.BackBufferHeight / (float)fixedHeight;
        return Math.Min(scaleByWidth, scaleByHeight);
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

    private Vector2 GetMouseWorldPosition(MouseState mouse)
    {
        Viewport vp = GraphicsDevice.Viewport;
        if (vp.Width <= 0)
            return cameraPos;

        float scale = (float)vp.Width / fixedWidth;
        Vector2 mouseInViewport = new Vector2(mouse.X - vp.X, mouse.Y - vp.Y);
        Vector2 mouseVirtual = mouseInViewport / scale;

        return (mouseVirtual - new Vector2(fixedWidth * 0.5f, fixedHeight * 0.5f)) / camera.Zoom + cameraPos;
    }

    // Like the MonoGame Gum tutorial: zoom the UI so it grows and shrinks with the game.
    private void SetUIZoom(float zoom)
    {
        zoom = Math.Max(zoom, 0.1f);
        SystemManagers.Default.Renderer.Camera.Zoom = zoom;
        GumService.Default.CanvasWidth = GraphicsDevice.Viewport.Width / zoom;
        GumService.Default.CanvasHeight = GraphicsDevice.Viewport.Height / zoom;
        GumService.Default.Root.UpdateLayout();
    }

    private void UpdateCamera(float dt)
    {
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
            player.Damaged += OnPlayerDamaged;
            player.Attacked += OnPlayerAttacked;
            player.LoadContent(Content, entityDataManager.CreateEntityVisuals("sprites/data/entities/jessiee", "idle_back"));
            player.LoadSlashContent(entityDataManager.CreateEntityVisuals("sprites/data/effects/slash", "slash").Sprite);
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
                        chest.IsInteracted += OnChestOpened;
                        entities.Add(chest);
                        break;

                    case DungeonTile.Enemy:
                        Enemy enemy = new Enemy(world, pathfindingGrid, player, currentLevel);
                        enemy.enemyPhysicsController.Teleport(worldPos);
                        enemy.IsKilled += OnEnemyKilled;
                        entities.Add(enemy);
                        break;

                    case DungeonTile.Portal:
                        Portal portal = new Portal(world);
                        portal.interactablePhysicsController.Teleport(worldPos);
                        portal.OnPortalActivated += OnPortalActivated;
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

    private void RemoveDestroyedEntities()
    {
        for (int i = entities.Count - 1; i >= 0; i--)
        {
            if (entities[i] is Enemy enemy && enemy.IsDead)
            {
                enemy.Destroy(world);
                entities.RemoveAt(i);
            }
        }
    }

    private void OnPlayerDamaged()
    {
        if (player.IsDead)
        {
            soundManager.Play(SfxId.PlayerDeath);
            return;
        }

        soundManager.Play(SfxId.PlayerHurt, volume: 0.75f, pitchVariance: 0.08f, minIntervalMs: 60);
        cameraShake.AddTrauma(0.65f);
    }

    private void OnPlayerAttacked()
    {
        soundManager.Play(SfxId.EnemyHit, volume: 0.7f, pitchVariance: 0.12f, minIntervalMs: 40);
        TriggerHitstop(0.075f);
        cameraShake.AddTrauma(0.65f);
    }

    private void OnChestOpened()
    {
        RewardPlayer(50, 0);
    }

    private void OnEnemyKilled()
    {
        RewardPlayer(20, 10);
    }

    // gives XP and HP to the player, HP never goes above the max
    private void RewardPlayer(float xp, float health)
    {
        if (player.IsDead) return;

        player.PlayerXP += xp;
        player.PlayerHealth = MathF.Min(player.MaxHealth, player.PlayerHealth + health);
    }

    private void OnPortalActivated()
    {
        pendingNextLevel = true;
    }

    private GameProgress TakeProgress()
    {
        List<EntityProgress> enemies = new List<EntityProgress>();
        foreach (Enemy enemy in entities.OfType<Enemy>())
        {
            if (!enemy.IsDead) enemies.Add(enemy.GetProgress());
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
            PlayerLevel = player.PlayerLevel,
            PlayerXP = player.PlayerXP,
            PlayerMaxHealth = player.MaxHealth,
            Enemies = enemies,
            Chests = chests
        };
    }

    private void RestoreProgress(GameProgress saved)
    {
        if (saved.Player != null)
        {
            player.SetProgress(saved.Player);
            player.PlayerLevel = saved.PlayerLevel;
            player.PlayerXP = saved.PlayerXP;
            if (saved.PlayerMaxHealth > 0) player.MaxHealth = saved.PlayerMaxHealth;
            player.PlayerHealth = MathF.Min(player.PlayerHealth, player.MaxHealth);
            cameraPos = player.PlayerPosition;
        }

        RestoreChests(saved.Chests);
        if (saved.Player != null) RestoreEnemies(saved.Enemies);
    }

    private void RestoreChests(List<EntityProgress> saved)
    {
        List<Chest> chests = entities.OfType<Chest>().ToList();
        for (int i = 0; i < chests.Count && i < saved.Count; i++)
        {
            chests[i].SetProgress(saved[i]);
        }
    }

    // enemies that were already killed are not in the save, so remove the extra ones
    private void RestoreEnemies(List<EntityProgress> saved)
    {
        List<Enemy> enemies = entities.OfType<Enemy>().ToList();
        for (int i = 0; i < enemies.Count; i++)
        {
            if (i < saved.Count)
            {
                enemies[i].SetProgress(saved[i]);
            }
            else
            {
                enemies[i].Destroy(world);
                entities.Remove(enemies[i]);
            }
        }
    }

    private void SaveAndQuit()
    {
        if (OnSaveAndQuit != null) OnSaveAndQuit();
    }

    private void TriggerHitstop(float duration)
    {
        hitstopTimer = MathF.Max(hitstopTimer, duration);
    }
}

public class FixedViewportAdapter : ViewportAdapter
{
    public override int VirtualWidth { get; }
    public override int VirtualHeight { get; }
    public override int ViewportWidth { get { return VirtualWidth; } }
    public override int ViewportHeight { get { return VirtualHeight; } }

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

// The in-game HUD: HP bar and XP bar at the bottom of the screen.
public class GameplayUI : Panel
{
    private readonly StatBar _hpBar;
    private readonly StatBar _xpBar;

    public GameplayUI()
    {
        Dock(Gum.Wireframe.Dock.Fill);

        StackPanel row = new StackPanel();
        row.Orientation = Orientation.Horizontal;
        row.Spacing = 32f;
        row.Anchor(Gum.Wireframe.Anchor.Bottom);
        row.Y = -8f;
        AddChild(row);

        _hpBar = new StatBar("HP", Color.Red);
        _xpBar = new StatBar("XP", new Color(0, 150, 255));
        row.AddChild(_hpBar);
        row.AddChild(_xpBar);
    }

    public void SetHealth(float current, float max)
    {
        _hpBar.SetValue(current, max);
    }

    public void SetXp(float current, float max)
    {
        _xpBar.SetValue(current, max);
    }

    public void Update()
    {
        _hpBar.Update();
        _xpBar.Update();
    }
}