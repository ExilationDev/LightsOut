using System;
using System.IO;
using Gum;
using Gum.DataTypes;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;
using RenderingLibrary;

namespace LightsOut.Scripts.Screens.File_menu;

// The black panel in the middle of the window, the mouse position, and small helpers to add things to the panel.
public class MenuUI
{
    public static readonly Color Grey = new Color(35, 35, 35);

    public Vector2 MousePoint { get; private set; } // where the mouse is, measured from the corner of the panel
    public bool MouseDown { get; private set; }     // is the left button held down?
    public int Wheel { get; private set; }          // scroll wheel: -1, 0 or 1

    private readonly GraphicsDevice _device;
    private readonly ContainerRuntime _panel = Box(0, 0, 300, 132);
    private readonly float _oldZoom = SystemManagers.Default.Renderer.Camera.Zoom; // put the zoom back when the menu closes
    private int _oldWheel = Mouse.GetState().ScrollWheelValue;

    public MenuUI(GraphicsDevice device)
    {
        _device = device;
        AddRect(_panel, -1, -1, 302, 134, new Color(200, 200, 200)); // the border
        AddRect(_panel, 0, 0, 300, 132, Color.Black);                // the black background
        GumService.Default.Root.Children.Add(_panel);
    }

    // Called every frame.
    public void Update()
    {
        // The zoom is a whole number so the pixel art stays sharp.
        int scale = Math.Max(1, _device.Viewport.Height / 270);
        SetZoom(scale);

        // Put the panel in the middle.
        _panel.X = (_device.Viewport.Width / scale - 300) / 2;
        _panel.Y = (_device.Viewport.Height / scale - 132) / 2;

        MouseState mouse = Mouse.GetState();
        MousePoint = new Vector2(mouse.X / (float)scale - _panel.X, mouse.Y / (float)scale - _panel.Y);
        MouseDown = mouse.LeftButton == ButtonState.Pressed;
        Wheel = Math.Sign(_oldWheel - mouse.ScrollWheelValue);
        _oldWheel = mouse.ScrollWheelValue;
    }

    // Closes the menu and cleans up.
    public void Close()
    {
        GumService.Default.Root.Children.Remove(_panel);
        Mouse.SetCursor(MouseCursor.Arrow);
        SetZoom(_oldZoom);
    }

    // Makes a new "sheet of paper" on the panel (one for each dialog).
    public ContainerRuntime AddLayer()
    {
        ContainerRuntime layer = Box(0, 0, 300, 132);
        _panel.Children.Add(layer);
        return layer;
    }

    // An empty box to put other things in.
    public static ContainerRuntime Box(int x, int y, int width, int height) =>
        new ContainerRuntime { X = x, Y = y, Width = width, Height = height };

    // Adds a coloured rectangle.
    public static ColoredRectangleRuntime AddRect(GraphicalUiElement parent, int x, int y, int width, int height, Color color)
    {
        var rect = new ColoredRectangleRuntime { X = x, Y = y, Width = width, Height = height, Color = color };
        parent.Children.Add(rect);
        return rect;
    }

    // The full path of the font, so it is found no matter which folder Gum uses.
    private static readonly string FontPath = Path.Combine(AppContext.BaseDirectory, "Content", "fonts", "jersey_10.fnt");

    // Adds a text.
    public static TextRuntime AddText(GraphicalUiElement parent, string text, int x, int y)
    {
        var element = new TextRuntime
        {
            UseCustomFont = true,
            CustomFontFile = FontPath,
            WidthUnits = DimensionUnitType.RelativeToChildren,
            HeightUnits = DimensionUnitType.RelativeToChildren,
            Width = 0,
            Height = 0,
            X = x,
            Y = y,
            Color = Color.White,
            Text = text
        };
        parent.Children.Add(element);
        return element;
    }

    private void SetZoom(float zoom)
    {
        SystemManagers.Default.Renderer.Camera.Zoom = zoom;
        GumService.Default.CanvasWidth = _device.Viewport.Width / zoom;
        GumService.Default.CanvasHeight = _device.Viewport.Height / zoom;
        GumService.Default.Root.UpdateLayout();
    }
}