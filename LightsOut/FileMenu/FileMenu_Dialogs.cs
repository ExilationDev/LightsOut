using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// One screen of the file menu. Keys: Tab / arrows move, Enter presses. Mouse works too.
// Other dialogs inherit from this one.
public class Dialog
{
    protected readonly MenuUI Ui;
    protected readonly ContainerRuntime Layer;
    protected readonly List<MenuButton> Buttons = new(); // in keyboard order
    protected int Field;       // selected button
    protected int Columns = 1; // buttons per row
    protected float Seconds;   // last frame time
    protected bool Active;     // false = nothing selected yet

    private readonly TextRuntime _message;
    private KeyboardState _keys;
    private Vector2 _lastMouse;

    public string Message { set => _message.Text = value; }
    protected int MessageY { set => _message.Y = value; }

    public Dialog(MenuUI ui)
    {
        Ui = ui;
        Layer = ui.AddLayer();
        Layer.Visible = false;
        _message = MenuUI.AddText(Layer, "", 16, 8);
    }

    // ------------------------------------------------------------ adding buttons
    public MenuButton AddBar(string text, int x, int y, int width, Action onClick) =>
        Add(new MenuButton(Layer, new Rectangle(x, y, width, 16), text, true, onClick));

    protected MenuButton Add(MenuButton button)
    {
        Buttons.Add(button);
        return button;
    }

    // ------------------------------------------------------------ open / close
    public virtual void Open()
    {
        Field = 0;
        Active = false;
        _lastMouse = Ui.MousePoint;
        _keys = Keyboard.GetState(); // so keys still held are not counted again
        Layer.Visible = true;
        Refresh(0);
    }

    public void Hide() => Layer.Visible = false;

    // ------------------------------------------------------------ every frame
    public void Update(float seconds)
    {
        KeyboardState before = _keys;
        _keys = Keyboard.GetState();

        HandleMoveKeys(before);
        if (JustPressed(Keys.Back, before)) Typed('\b');

        if (JustPressed(Keys.Enter, before)) Enter();
        else Refresh(seconds);
    }

    private bool JustPressed(Keys key, KeyboardState before) => _keys.IsKeyDown(key) && before.IsKeyUp(key);

    private void HandleMoveKeys(KeyboardState before)
    {
        if (JustPressed(Keys.Tab, before)) { Active = true; Move(_keys.IsKeyDown(Keys.LeftShift) ? -1 : 1); }
        if (JustPressed(Keys.Down, before)) { Active = true; Move(Columns); }
        if (JustPressed(Keys.Up, before)) { Active = true; Move(-Columns); }

        bool rightWorked = JustPressed(Keys.Right, before) && Side(1);
        bool leftWorked = JustPressed(Keys.Left, before) && Side(-1);
        if (rightWorked || leftWorked) Active = true;
    }

    // Updates texts, then animates every button
    private void Refresh(float seconds)
    {
        Seconds = seconds;
        Show();

        bool mouseMoved = Ui.MousePoint != _lastMouse; // only a moving mouse takes the selection
        _lastMouse = Ui.MousePoint;

        bool mouseOverAButton = false;
        for (int i = 0; i < Buttons.Count; i++)
        {
            bool isSelected = Active && i == Field;
            bool mouseIsOver = Buttons[i].Animate(seconds, Ui, isSelected);
            mouseOverAButton |= mouseIsOver;

            if (mouseIsOver && mouseMoved) { Field = i; Active = true; }
        }
        Mouse.SetCursor(mouseOverAButton ? MouseCursor.Hand : MouseCursor.Arrow);
    }

    // ------------------------------------------------------------ for child dialogs to override
    public virtual void Typed(char letter) { }                // '\b' = Backspace
    protected virtual void Enter() => Buttons[Field].Press();
    protected virtual void Show() { }                         // update this dialog's texts

    // Left (-1) / Right (+1). Return true if it did something.
    protected virtual bool Side(int direction)
    {
        if (Columns <= 1) return false;
        Move(direction);
        return true;
    }

    // Next button, skipping hidden ones
    protected virtual void Move(int step)
    {
        do Field = (Field + step + Buttons.Count) % Buttons.Count;
        while (!Buttons[Field].Visible);
    }
}