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

// the black panel in the middle + mouse info + helpers for adding stuff to it
//
// Gum basics (same ideas as the "Implementing UI with Gum" chapters of the MonoGame tutorial):
//   Root     : Gum updates and draws everything that is added under GumService.Default.Root (AddToRoot)
//   Runtimes : the building blocks we create in code
//                ContainerRuntime        = an invisible box that holds other elements (Panel is its Forms version)
//                ColoredRectangleRuntime = a solid colored box
//                TextRuntime             = text
//   Forms    : ready-made controls like Button and Slider (OptionsDialog uses a Slider)
//   Zoom     : Camera.Zoom makes the pixel art bigger, so one Gum unit = several screen pixels
public class MenuUI
{
    public static readonly Color Grey = new Color(35, 35, 35);

    public const int DefaultWidth = 300, DefaultHeight = 132;

    private const int FitWidth = 320, FitHeight = 270;   // the window size the panel is made to fit in

    public Vector2 MousePoint { get; private set; } // mouse position relative to the panel
    public bool MouseDown { get; private set; }
    public int Wheel { get; private set; }          // scroll: -1, 0 or 1

    private readonly GraphicsDevice _device;
    private readonly ContainerRuntime _panel = Box(0, 0, DefaultWidth, DefaultHeight);
    private readonly ColoredRectangleRuntime _border, _background;
    private readonly float _oldZoom = SystemManagers.Default.Renderer.Camera.Zoom;
    private int _width = DefaultWidth, _height = DefaultHeight;
    private int _oldWheel = Mouse.GetState().ScrollWheelValue;

    public MenuUI(GraphicsDevice device)
    {
        _device = device;
        _border = AddRect(_panel, -1, -1, DefaultWidth + 2, DefaultHeight + 2, new Color(200, 200, 200));
        _background = AddRect(_panel, 0, 0, DefaultWidth, DefaultHeight, Color.Black);
        _panel.AddToRoot(); // from now on Gum updates and draws the panel
    }

    // resize the panel (for popups)
    public void SetPanelSize(int width, int height)
    {
        if (width == _width && height == _height) return;

        _width = width;
        _height = height;
        _panel.Width = width;
        _panel.Height = height;
        _background.Width = width;
        _background.Height = height;
        _border.Width = width + 2;
        _border.Height = height + 2;
        Update();
    }

    public void Update()
    {
        // Zoom makes the panel fit the window.
        // Big window: whole numbers (2, 3, 4...) keep the pixel art sharp.
        // Small window: a zoom below 1 (like 0.5) shrinks the panel, so it is never cut off.
        float scale = Math.Min(_device.Viewport.Width / (float)FitWidth, _device.Viewport.Height / (float)FitHeight);
        if (scale >= 1f) scale = (int)scale;
        scale = Math.Max(scale, 0.1f);   // a minimized window must not divide by zero
        SetZoom(scale);

        // keep it centered
        _panel.X = (_device.Viewport.Width / scale - _width) / 2;
        _panel.Y = (_device.Viewport.Height / scale - _height) / 2;

        MouseState mouse = Mouse.GetState();
        MousePoint = new Vector2(mouse.X / scale - _panel.X, mouse.Y / scale - _panel.Y);
        MouseDown = mouse.LeftButton == ButtonState.Pressed;
        Wheel = Math.Sign(_oldWheel - mouse.ScrollWheelValue);
        _oldWheel = mouse.ScrollWheelValue;
    }

    // remove the panel and put the zoom/cursor back
    public void Close()
    {
        _panel.RemoveFromRoot();
        Mouse.SetCursor(MouseCursor.Arrow);
        SetZoom(_oldZoom);
    }

    // each dialog gets its own layer
    public ContainerRuntime AddLayer()
    {
        ContainerRuntime layer = Box(0, 0, DefaultWidth, DefaultHeight);
        _panel.Children.Add(layer);
        return layer;
    }

    // a box with a position and size (children are placed relative to it)
    public static ContainerRuntime Box(int x, int y, int width, int height)
    {
        return new ContainerRuntime { X = x, Y = y, Width = width, Height = height };
    }

    public static ColoredRectangleRuntime AddRect(GraphicalUiElement parent, int x, int y, int width, int height, Color color)
    {
        var rect = new ColoredRectangleRuntime { X = x, Y = y, Width = width, Height = height, Color = color };
        parent.Children.Add(rect);
        return rect;
    }

    // full path so the font is always found (a short path like "fonts/..." breaks once Gum loads another project)
    // public so the debug menu uses the same font
    public static readonly string FontPath = Path.Combine(AppContext.BaseDirectory, "Content", "fonts", "jersey_10.fnt");

    // text in the Jersey bitmap font. Width and height follow the text itself (RelativeToChildren)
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

    // zoom = scale of the pixel art. The canvas is the size of Gum's "screen" in Gum units
    private void SetZoom(float zoom)
    {
        SystemManagers.Default.Renderer.Camera.Zoom = zoom;
        GumService.Default.CanvasWidth = _device.Viewport.Width / zoom;
        GumService.Default.CanvasHeight = _device.Viewport.Height / zoom;
        GumService.Default.Root.UpdateLayout();
    }
}