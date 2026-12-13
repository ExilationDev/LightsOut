using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RenderingLibrary;

namespace LightsOut.Scripts.Screens.Art_menu;

/// <summary>The mouse, as the art menu sees it: where it is and whether it just clicked.</summary>
public class MenuPointer
{
    private bool _wasDown;
    private bool _ignoreClicks;

    /// <summary>Mouse position on the art menu (not the window).</summary>
    public Vector2 Position { get; private set; }

    /// <summary>True only on the frame the left button went down.</summary>
    public bool Clicked { get; private set; }

    public void Update()
    {
        MouseState mouse = Mouse.GetState();
        Position = new Vector2(mouse.X, mouse.Y) / SystemManagers.Default.Renderer.Camera.Zoom;

        bool down = mouse.LeftButton == ButtonState.Pressed;
        if (!down) _ignoreClicks = false;
        Clicked = down && !_wasDown && !_ignoreClicks;
        _wasDown = down;
    }

    /// <summary>
    /// Ignore the click that is still being held (for example the click that closed the database menu),
    /// so it does not press a sign of this menu by accident.
    /// </summary>
    public void IgnoreClicksUntilReleased() => _ignoreClicks = true;

    public bool IsOver(GraphicalUiElement element) =>
        element != null
        && Position.X >= element.AbsoluteLeft && Position.X <= element.AbsoluteRight
        && Position.Y >= element.AbsoluteTop && Position.Y <= element.AbsoluteBottom;
}