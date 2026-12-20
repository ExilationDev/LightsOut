using System;
using System.Text;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using LightsOut.Scripts.DebugCode;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Input;
using MonoGameLibrary;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Debug;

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

    public void UpdateInfo(GameplayScreen gameplayScreen, Player player, OrthographicCamera camera, World world, WorldGeneration worldGeneration, PhysicsDebugRenderer physicsDebugRenderer, GameTime gameTime)
    {
        Vector2 roundedPos = new Vector2(
            MathF.Round(camera.Position.X),
            MathF.Round(camera.Position.Y)
        );

        Vector2 subpixelOffset = camera.Position - roundedPos;

        if (keyboardState.WasKeyPressed(Keys.F6)) physicsDebugRenderer.Enabled = !physicsDebugRenderer.Enabled;

        info.Text = debugNavigatorState switch
        {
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
            CurrentLevel: {gameplayScreen.currentLevel}
            WorldSeed: {gameplayScreen.worldSeed}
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
            DebugNavigatorState.Entities => $"""
            Performance FPS: {PerfStats.Fps}
            Total Average MS: {PerfStats.TotalAvgMs}ms
            AI (all): {string.Format("{0:0.00}", PerfStats.Ai.AvgMs)}ms (peak {string.Format("{0:0.00}", PerfStats.Ai.PeakMs)}ms)
            A* AI: {string.Format("{0:0.00}", PerfStats.Pathfind.AvgMs)}ms (peak {string.Format("{0:0.00}", PerfStats.Pathfind.PeakMs)}ms)
            Physics: {string.Format("{0:0.00}", PerfStats.Physics.AvgMs)}ms (peak {string.Format("{0:0.00}", PerfStats.Physics.PeakMs)}ms)
            Draw: {string.Format("{0:0.00}", PerfStats.Draw.AvgMs)}ms (peak {string.Format("{0:0.00}", PerfStats.Draw.PeakMs)}ms)
            Repath Updates: {string.Format("{0:0.0}", PerfStats.AvgRepathsPerUpdate)}ms (peak {PerfStats.PeakRepathsPerUpdate}ms)
            GC: {PerfStats.GcGen0}/{PerfStats.GcGen1}/{PerfStats.GcGen2} | Alloc: {PerfStats.AllocatedMbPerSec:0.0} MB/s
            Bodies: {PerfStats.Bodies} | Contacts: {PerfStats.Contacts}
            """,
            DebugNavigatorState.Game => $"""
            Game FPS: {FpsCounter.CurrentFps}
            GameResolution: {Core.GraphicsDevice.Viewport.Width} X {Core.GraphicsDevice.Viewport.Height}
            DisplayResolution: {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width} X {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}
            ActiveGPU: {Core.GraphicsDevice.Adapter.Description}
            """,
            _ => "Nothing to see here, unfortunately"
        };
    }
}
