using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace LightsOut.Scripts.Screens.Art_menu;

// Mouse position and clicks, in the art menu's own size.
public class MenuPointer
{
    private bool _wasDown;
    private bool _ignoreClicks;

    public Vector2 Position { get; private set; }

    // True only on the frame the button goes down
    public bool Clicked { get; private set; }

    public void Update(Viewport viewport, int designWidth, int designHeight)
    {
        MouseState mouse = Mouse.GetState();

        // The picture is stretched over the window, so scale straight to the design size
        if (viewport.Width > 0 && viewport.Height > 0)
        {
            Position = new Vector2(
                mouse.X * designWidth / (float)viewport.Width,
                mouse.Y * designHeight / (float)viewport.Height);
        }

        bool down = mouse.LeftButton == ButtonState.Pressed;
        if (!down) _ignoreClicks = false;
        Clicked = down && !_wasDown && !_ignoreClicks;
        _wasDown = down;
    }

    // Skip the click that is still held from the previous menu
    public void IgnoreClicksUntilReleased() => _ignoreClicks = true;

    public bool IsOver(GraphicalUiElement element) =>
        element != null
        && Position.X >= element.AbsoluteLeft && Position.X <= element.AbsoluteRight
        && Position.Y >= element.AbsoluteTop && Position.Y <= element.AbsoluteBottom;
}