using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace LightsOut.Scripts.Screens.Art_menu;

// the mouse for the art menu: where it is and if it clicked
public class MenuPointer
{
    private bool _wasDown;
    private bool _ignoreClicks;

    public Vector2 Position { get; private set; }

    public bool Clicked { get; private set; }

    // pictureArea = where the picture is drawn in the window (can go outside if cropped)
    public void Update(Rectangle pictureArea, int designWidth, int designHeight)
    {
        MouseState mouse = Mouse.GetState();

        UpdatePosition(mouse, pictureArea, designWidth, designHeight);
        UpdateClick(mouse);
    }

    // convert window mouse position to the art's design size
    private void UpdatePosition(MouseState mouse, Rectangle pictureArea, int designWidth, int designHeight)
    {
        if (pictureArea.Width <= 0)
        {
            return;
        }

        if (pictureArea.Height <= 0)
        {
            return;
        }

        float x = (mouse.X - pictureArea.X) * designWidth / (float)pictureArea.Width;
        float y = (mouse.Y - pictureArea.Y) * designHeight / (float)pictureArea.Height;
        Position = new Vector2(x, y);
    }

    // Clicked is true only on the frame the button goes down
    private void UpdateClick(MouseState mouse)
    {
        bool down = mouse.LeftButton == ButtonState.Pressed;

        if (down == false)
        {
            _ignoreClicks = false;
        }

        bool justPressed = down && _wasDown == false;
        Clicked = justPressed && _ignoreClicks == false;
        _wasDown = down;
    }

    // ignore clicks until the button is let go (so a leftover click doesn't hit something)
    public void IgnoreClicksUntilReleased()
    {
        _ignoreClicks = true;
    }

    // true if the pointer is inside the element
    public bool IsOver(GraphicalUiElement element)
    {
        if (element == null)
        {
            return false;
        }

        bool insideX = Position.X >= element.AbsoluteLeft && Position.X <= element.AbsoluteRight;
        bool insideY = Position.Y >= element.AbsoluteTop && Position.Y <= element.AbsoluteBottom;
        return insideX && insideY;
    }
}