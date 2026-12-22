using System;
using System.Collections.Generic;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using LightsOut.Scripts.DebugCode;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Physics;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.Screens.File_menu;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Input;
using MonoGameLibrary;
using nkast.Aether.Physics2D.Dynamics;
using RenderingLibrary;

namespace LightsOut.Scripts.Debug;

public class GameplayDebugUI : Panel
{
    // sizes are in game pixels (the game view is 480x270). The window scale is applied on top,
    // so the debug text shrinks and grows together with the game and the pause menu
    private const float TextSize = 0.5f;
    private const int Margin = 8;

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
    private readonly List<Label> labels = new List<Label>();
    Label navigator;
    Label info;

    string navigatorString;

    public GameplayDebugUI()
    {
        Dock(Gum.Wireframe.Dock.Fill);

        panel = new StackPanel();

        AddLabel("========== DEBUG MODE (press F5 to disable) ==========\n");
        navigator = AddLabel();
        info = AddLabel();
        UpdateNavigator();

        AddChild(panel);
        IsVisible = false;
    }

    // a label in the Jersey font, same as the menus
    private Label AddLabel(string text = "")
    {
        Label label = new Label { Text = text };
        TextRuntime font = (TextRuntime)label.TextComponent;
        font.UseCustomFont = true;
        font.CustomFontFile = MenuUI.FontPath;
        font.FontScale = TextSize;
        labels.Add(label);
        panel.AddChild(label);
        return label;
    }

    // viewScale = how much the game view is scaled to fit the window
    // Gum's zoom (set by the menus) is divided out, so the debug text only follows the window scale
    private void FitToWindow(float viewScale)
    {
        float zoom = SystemManagers.Default.Renderer.Camera.Zoom;
        float margin = Margin * viewScale / zoom;

        panel.X = margin;
        panel.Y = margin;
        panel.Width = -margin * 2;
        panel.Height = -margin * 2;

        foreach (Label label in labels)
        {
            TextRuntime font = (TextRuntime)label.TextComponent;
            font.FontScale = TextSize * viewScale / zoom;
        }
    }

    public void Update(float viewScale)
    {
        FitToWindow(viewScale);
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

        switch (debugNavigatorState)
        {
            case DebugNavigatorState.Player:
                info.Text = $"""
            PlayerSpeed: {player.PlayerSpeed}
            PlayerPosition: {player.PlayerPosition}
            PlayerVelocity: {player.PlayerVelocity}
            InputMovement: {player.InputMovement}
            PreviousMovement: {player.PreviousMovement}
            AnimationState: {player.AnimationState}
            """;
                break;
            case DebugNavigatorState.Camera:
                info.Text = $"""
            CameraPosition: {camera.Position}
            CameraZoom: {camera.Zoom}
            CameraBoundView: {camera.BoundingRectangle}
            SubpixelOffsetInterval: {new Vector2(
                -(1f + subpixelOffset.X * camera.Zoom) * Core.GraphicsDevice.Viewport.Width / camera.BoundingRectangle.Width - 2,
                -(1f + subpixelOffset.Y * camera.Zoom) * Core.GraphicsDevice.Viewport.Width / camera.BoundingRectangle.Width - 2
            )}
            """;
                break;
            case DebugNavigatorState.World:
                info.Text = $"""
            TileSize: {worldGeneration.TileSize}
            CurrentLevel: {gameplayScreen.currentLevel}
            WorldSeed: {gameplayScreen.worldSeed}
            WorldSize: {new Vector2(worldGeneration.Width * worldGeneration.TileSize, worldGeneration.Height * worldGeneration.TileSize)}
            RoomCount: {worldGeneration.RoomCount}
            CandidateRoomCount: {worldGeneration.CandidateRoomCount}
            MainRoom: {new Vector2(worldGeneration.GetMainRoom().CenterX * worldGeneration.TileSize, worldGeneration.GetMainRoom().CenterY * worldGeneration.TileSize)}
            """;
                break;
            case DebugNavigatorState.Colliders:
                info.Text = $"""
            DrawColliderGizmos: {physicsDebugRenderer.Enabled} (press F6 to enable/disable)
            ContactCount: {world.ContactCount}
            ProxyCount: {world.ProxyCount}
            """;
                break;
            case DebugNavigatorState.Entities:
                info.Text = $"""
            Performance FPS: {PerfStats.Fps}
            Total Average MS: {PerfStats.TotalAvgMs}ms
            AI (all): {PerfStats.Ai.AvgMs:0.00}ms (peak {PerfStats.Ai.PeakMs:0.00}ms)
            A* AI: {PerfStats.Pathfind.AvgMs:0.00}ms (peak {PerfStats.Pathfind.PeakMs:0.00}ms)
            Physics: {PerfStats.Physics.AvgMs:0.00}ms (peak {PerfStats.Physics.PeakMs:0.00}ms)
            Draw: {PerfStats.Draw.AvgMs:0.00}ms (peak {PerfStats.Draw.PeakMs:0.00}ms)
            Repath Updates: {PerfStats.AvgRepathsPerUpdate:0.0} (peak {PerfStats.PeakRepathsPerUpdate})
            GC: {PerfStats.GcGen0}/{PerfStats.GcGen1}/{PerfStats.GcGen2} | Alloc: {PerfStats.AllocatedMbPerSec:0.0} MB/s
            Bodies: {PerfStats.Bodies} | Contacts: {PerfStats.Contacts}
            """;
                break;
            case DebugNavigatorState.Game:
                info.Text = $"""
            FPS: {FpsCounter.CurrentFps}
            GameResolution: {Core.GraphicsDevice.Viewport.Width} X {Core.GraphicsDevice.Viewport.Height}
            DisplayResolution: {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width} X {GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height}
            ActiveGPU: {Core.GraphicsDevice.Adapter.Description}
            """;
                break;
            default:
                info.Text = "Nothing to see here, unfortunately";
                break;
        }
    }
}
