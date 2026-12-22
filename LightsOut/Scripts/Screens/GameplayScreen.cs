using RenderingLibrary.Graphics;
using Gum.GueDeriving;
using Gum.DataTypes;
using Gum.Converters;
using System;
using System.Collections.Generic;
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
using Microsoft.Xna.Framework.Audio;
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
    private GameOverScreen gameOverScreen;
    private bool isLeaving;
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

        if (pausePressed && !player.IsDead) // no pause during the death animation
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
        UpdateHud(gameTime);

        UpdateDebugUI(gameTime);

        if (player.IsDead) UpdateGameOver(dt);

        if (pendingNextLevel)
        {
            pendingNextLevel = false;
            LoadWorldLevel(currentLevel + 1);
        }
    }

    // death animation first, then the blinking GAME OVER, then the main menu
    private void UpdateGameOver(float dt)
    {
        if (!player.DeathAnimationFinished) return; // still animating

        gameplayUI.IsVisible = false;
        gameOverScreen.Update(dt);

        if (gameOverScreen.IsFinished && !isLeaving)
        {
            isLeaving = true; // leave only once
            ReturnToMainMenu();
        }
    }

    // Keep the debug HUD scaled to the game view while paused or running.
    private void UpdateDebugUI(GameTime gameTime)
    {
        gameplayDebugUI.Update(GetViewScale());
        gameplayDebugUI.UpdateInfo(this, player, camera, world, worldGeneration, physicsDebugRenderer, gameTime);
    }

    private void UpdateHud(GameTime gameTime)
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
        gameplayUI.Update(gameTime);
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

        SoundEffect failSound = Content.Load<SoundEffect>("sfx/Failure5");
        gameOverScreen = new GameOverScreen(failSound);
        gameOverScreen.AddToRoot();

        gameplayDebugUI = new GameplayDebugUI();
        gameplayDebugUI.AddToRoot();

        pauseMenu = new PauseMenu(Game, ReturnToMainMenu);
        previousKeys = Keyboard.GetState();

        GameProgress saved = GameSession.Progress;
        int startLevel = currentLevel;
        if (saved != null) startLevel = saved.Level;
        LoadWorldLevel(startLevel);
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
        if (pauseMenu != null) pauseMenu.Close();
        SetUIZoom(oldZoom);
        if (gameplayUI != null) gameplayUI.RemoveFromRoot();
        if (gameOverScreen != null) gameOverScreen.RemoveFromRoot();
        if (gameplayDebugUI != null) gameplayDebugUI.RemoveFromRoot();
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
            GameSession.ClearState(); // save file stays, save state is gone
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
        foreach (Enemy enemy in FindEnemies())
        {
            if (!enemy.IsDead) enemies.Add(enemy.GetProgress());
        }

        List<EntityProgress> chests = new List<EntityProgress>();
        foreach (Chest chest in FindChests())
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
        List<Chest> chests = FindChests();
        for (int i = 0; i < chests.Count && i < saved.Count; i++)
        {
            chests[i].SetProgress(saved[i]);
        }
    }

    // enemies that were already killed are not in the save, so remove the extra ones
    private void RestoreEnemies(List<EntityProgress> saved)
    {
        List<Enemy> enemies = FindEnemies();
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

    // only the enemies from the entity list
    private List<Enemy> FindEnemies()
    {
        List<Enemy> found = new List<Enemy>();
        foreach (Entity entity in entities)
        {
            if (entity is Enemy enemy) found.Add(enemy);
        }
        return found;
    }

    // only the chests from the entity list
    private List<Chest> FindChests()
    {
        List<Chest> found = new List<Chest>();
        foreach (Entity entity in entities)
        {
            if (entity is Chest chest) found.Add(chest);
        }
        return found;
    }

    // Game1 connects OnSaveAndQuit to "go to the main menu"
    private void ReturnToMainMenu()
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

        _hpBar = new StatBar(
            prefix: "HP",
            fillColor: Color.Red,
            labelAlignment: HorizontalAlignment.Right);
        _xpBar = new StatBar(
            prefix: "XP",
            fillColor: new Color(0, 150, 255),
            labelAlignment: HorizontalAlignment.Left);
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

    public void Update(GameTime gameTime)
    {
        float deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _hpBar.Update(deltaSeconds);
        _xpBar.Update(deltaSeconds);
    }
}

// The GAME OVER screen: a black screen with blinking red text.
// Same idea as the pause panel in the MonoGame Gum tutorial:
// a Panel that fills the screen, added with AddToRoot() and hidden until needed.
public class GameOverScreen : Panel
{
    private const float DelayTime = 0.2f; // wait after the death animation
    private const float ShowTime = 3.5f;  // how long GAME OVER stays

    private readonly TextRuntime title;
    private readonly SoundEffect failSound;
    private float time;

    public bool IsFinished { get { return time >= DelayTime + ShowTime; } }

    public GameOverScreen(SoundEffect sound)
    {
        failSound = sound;
        Dock(Gum.Wireframe.Dock.Fill);

        ColoredRectangleRuntime background = new ColoredRectangleRuntime();
        background.WidthUnits = DimensionUnitType.RelativeToParent;
        background.HeightUnits = DimensionUnitType.RelativeToParent;
        background.Width = 0f;
        background.Height = 0f;
        background.Color = Color.Black;
        Visual.AddChild(background);

        title = new TextRuntime();
        title.UseCustomFont = true;
        title.CustomFontFile = MenuUI.FontPath;
        title.FontScale = 2f;
        title.Text = "GAME OVER";
        title.Color = Color.Red;
        title.XUnits = GeneralUnitType.PixelsFromMiddle;
        title.YUnits = GeneralUnitType.PixelsFromMiddle;
        title.XOrigin = HorizontalAlignment.Center;
        title.YOrigin = VerticalAlignment.Center;
        Visual.AddChild(title);

        IsVisible = false; // shown only after the death animation
    }

    // the quiet gaps in Failure5.wav, in seconds from the start of the sound
    private bool IsBetweenNotes(float soundTime)
    {
        if (soundTime >= 0.45f && soundTime < 0.65f) return true;
        if (soundTime >= 0.90f && soundTime < 1.00f) return true;
        if (soundTime >= 1.45f && soundTime < 1.70f) return true;
        return false;
    }

    // call every frame once the death animation is finished
    public void Update(float seconds)
    {
        time += seconds;
        if (time < DelayTime) return;

        // runs only once, on the frame GAME OVER appears
        if (!IsVisible)
        {
            IsVisible = true;
            if (GameSession.SfxEnabled) failSound.Play();
        }

        // the text is on while a note plays and off between notes
        title.Visible = !IsBetweenNotes(time - DelayTime);
    }
}
