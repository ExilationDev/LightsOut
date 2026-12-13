using System;
using Gum;
using Gum.DataTypes;
using Gum.GueDeriving;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RenderingLibrary;

namespace LightsOut.Scripts.Screens.File_menu;

/// <summary>
/// The small black panel in the middle of the window that holds the database / save-file dialogs.
/// It also reads the mouse for the dialogs and offers helpers to build Gum elements.
/// </summary>
public class MenuUI
{
    public const int PanelWidth = 300;
    public const int PanelHeight = 132;
    public const string FontFile = "fonts/jersey_10.fnt";

    public static readonly Color Grey = new Color(35, 35, 35);

    // The panel is designed for a 480x270 picture. It zooms in whole steps so pixel art stays sharp.
    private const int ReferenceHeight = 270;

    private readonly GraphicsDevice _device;
    private readonly ContainerRuntime _panel = Box(0, 0, PanelWidth, PanelHeight);
    private readonly float _zoomBeforeOpen = SystemManagers.Default.Renderer.Camera.Zoom; // restored by Close()
    private int _previousWheel = Mouse.GetState().ScrollWheelValue;

    /// <summary>Mouse position measured from the panel's top-left corner.</summary>
    public Vector2 MousePoint { get; private set; }
    public bool MouseDown { get; private set; }

    /// <summary>Scroll wheel this frame: -1, 0 or 1.</summary>
    public int Wheel { get; private set; }

    public bool IsClosed { get; private set; }

    public MenuUI(GraphicsDevice device)
    {
        _device = device;
        AddRect(_panel, -1, -1, PanelWidth + 2, PanelHeight + 2, new Color(200, 200, 200)); // border
        AddRect(_panel, 0, 0, PanelWidth, PanelHeight, Color.Black);                        // background
        GumService.Default.Root.Children.Add(_panel);
    }

    /// <summary>Call every frame.</summary>
    public void Update()
    {
        int scale = Math.Max(1, _device.Viewport.Height / ReferenceHeight);
        ApplyZoom(scale);

        _panel.X = (_device.Viewport.Width / scale - PanelWidth) / 2;
        _panel.Y = (_device.Viewport.Height / scale - PanelHeight) / 2;

        MouseState mouse = Mouse.GetState();
        MousePoint = new Vector2(mouse.X / (float)scale - _panel.X, mouse.Y / (float)scale - _panel.Y);
        MouseDown = mouse.LeftButton == ButtonState.Pressed;
        Wheel = Math.Sign(_previousWheel - mouse.ScrollWheelValue);
        _previousWheel = mouse.ScrollWheelValue;
    }

    /// <summary>Removes the panel and puts the old zoom back.</summary>
    public void Close()
    {
        if (IsClosed) return;
        IsClosed = true;

        GumService.Default.Root.Children.Remove(_panel);
        Mouse.SetCursor(MouseCursor.Arrow);
        ApplyZoom(_zoomBeforeOpen);
    }

    /// <summary>Adds a new empty "sheet" on top of the panel (one per dialog).</summary>
    public ContainerRuntime AddLayer()
    {
        ContainerRuntime layer = Box(0, 0, PanelWidth, PanelHeight);
        _panel.Children.Add(layer);
        return layer;
    }

    // ------------------------------------------------------------------ element helpers

    public static ContainerRuntime Box(int x, int y, int width, int height) =>
        new ContainerRuntime { X = x, Y = y, Width = width, Height = height };

    public static ColoredRectangleRuntime AddRect(GraphicalUiElement parent, int x, int y, int width, int height, Color color)
    {
        var rect = new ColoredRectangleRuntime { X = x, Y = y, Width = width, Height = height, Color = color };
        parent.Children.Add(rect);
        return rect;
    }

    public static TextRuntime AddText(GraphicalUiElement parent, string text, int x, int y)
    {
        var label = new TextRuntime
        {
            UseCustomFont = true,
            CustomFontFile = FontFile,
            WidthUnits = DimensionUnitType.RelativeToChildren,
            HeightUnits = DimensionUnitType.RelativeToChildren,
            Width = 0,
            Height = 0,
            X = x,
            Y = y,
            Color = Color.White,
            Text = text
        };
        parent.Children.Add(label);
        return label;
    }

    private void ApplyZoom(float zoom)
    {
        SystemManagers.Default.Renderer.Camera.Zoom = zoom;
        GumService.Default.CanvasWidth = _device.Viewport.Width / zoom;
        GumService.Default.CanvasHeight = _device.Viewport.Height / zoom;
        GumService.Default.Root.UpdateLayout();
    }
}