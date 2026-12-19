using System;
using Gum.Forms.Controls;
using Gum.GueDeriving;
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
    Label navigator;
    Label info;

    string navigatorString;

    public GameplayDebugUI()
    {
        Dock(Gum.Wireframe.Dock.Fill);

        panel = new StackPanel { X = 32, Y = 32, Width = -48, Height = -48 };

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
        font.FontScale = 2f;
        panel.AddChild(label);
        return label;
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