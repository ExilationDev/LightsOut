using Microsoft.Xna.Framework.Input;

namespace LightsOut.Scripts.Screens;

// Checks if the player wants to skip (Space, Enter or left click)
public class SkipButton
{
    private bool _wasDown;

    public void Reset()
    {
        // ignore keys that are already held when the screen opens
        _wasDown = true;
    }

    // true only on the frame the button goes down
    public bool WasPressed()
    {
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();

        bool isDown = keyboard.IsKeyDown(Keys.Space)
                      || keyboard.IsKeyDown(Keys.Enter)
                      || mouse.LeftButton == ButtonState.Pressed;

        bool pressed = isDown && !_wasDown;
        _wasDown = isDown;
        return pressed;
    }
}
