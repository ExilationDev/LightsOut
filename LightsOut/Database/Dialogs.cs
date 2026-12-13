using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// A Dialog is ONE screen of the file menu. It owns a list of buttons.
//   Keys:  Tab / Up / Down = go to another button,  Enter = press the button.
//   The mouse can hover and click the buttons too.
// The other dialogs (PickerDialog, OptionsDialog, ...) inherit from this class
// and only add what is different about them.
public class Dialog
{
    protected readonly MenuUI Ui;                        // the black panel in the middle of the window
    protected readonly ContainerRuntime Layer;           // this dialog's own "sheet of paper" on the panel
    protected readonly List<MenuButton> Buttons = new(); // all buttons, in keyboard order
    protected int Field;       // which button is selected (its place in Buttons)
    protected int Columns = 1; // buttons in one row (2 = a grid with 2 columns)
    protected float Seconds;   // how long the last frame took
    protected bool Active;     // false = nothing is selected yet (waiting for a hover or a key)

    private readonly TextRuntime _message; // the text at the top of the dialog
    private KeyboardState _keys;           // the keys held down right now
    private Vector2 _lastMouse;            // where the mouse was in the last frame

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
    // A "bar" button: a flat button that turns white when selected.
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
        _keys = Keyboard.GetState(); // remember keys that are still held, so they are not counted again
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

    // True only on the frame the key goes down.
    private bool JustPressed(Keys key, KeyboardState before) => _keys.IsKeyDown(key) && before.IsKeyUp(key);

    // Tab, Up, Down, Left and Right.
    private void HandleMoveKeys(KeyboardState before)
    {
        if (JustPressed(Keys.Tab, before)) { Active = true; Move(_keys.IsKeyDown(Keys.LeftShift) ? -1 : 1); }
        if (JustPressed(Keys.Down, before)) { Active = true; Move(Columns); }
        if (JustPressed(Keys.Up, before)) { Active = true; Move(-Columns); }

        bool rightWorked = JustPressed(Keys.Right, before) && Side(1);
        bool leftWorked = JustPressed(Keys.Left, before) && Side(-1);
        if (rightWorked || leftWorked) Active = true;
    }

    // Updates the texts, then lets every button animate (hover, colour, ...).
    private void Refresh(float seconds)
    {
        Seconds = seconds;
        Show();

        bool mouseMoved = Ui.MousePoint != _lastMouse; // only a moving mouse may take the selection
        _lastMouse = Ui.MousePoint;

        bool mouseOverAButton = false;
        for (int i = 0; i < Buttons.Count; i++)
        {
            bool isSelected = Active && i == Field;
            bool mouseIsOver = Buttons[i].Animate(seconds, Ui, isSelected);
            mouseOverAButton |= mouseIsOver;

            if (mouseIsOver && mouseMoved) { Field = i; Active = true; } // hovered = selected
        }
        Mouse.SetCursor(mouseOverAButton ? MouseCursor.Hand : MouseCursor.Arrow);
    }

    // ------------------------------------------------------------ things a dialog can change
    public virtual void Typed(char letter) { }                // a letter was typed ('\b' = Backspace)
    protected virtual void Enter() => Buttons[Field].Press(); // Enter presses the selected button
    protected virtual void Show() { }                         // update the texts of this dialog

    // Left (-1) or Right (+1). Return true if something happened.
    protected virtual bool Side(int direction)
    {
        if (Columns <= 1) return false;
        Move(direction);
        return true;
    }

    // Go to the next button. Hidden buttons are skipped.
    protected virtual void Move(int step)
    {
        do Field = (Field + step + Buttons.Count) % Buttons.Count;
        while (!Buttons[Field].Visible);
    }
}