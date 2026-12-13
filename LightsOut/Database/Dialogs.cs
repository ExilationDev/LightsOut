using System;
using System.Collections.Generic;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace LightsOut.Scripts.Screens.File_menu;

/// <summary>
/// One screen of buttons inside the menu panel.
/// Keyboard: Tab / Up / Down / Left / Right move the selection, Enter presses, Backspace goes to Typed('\b').
/// Mouse: hovering selects a button, clicking presses it.
/// </summary>
public class Dialog
{
    protected readonly MenuUI Ui;
    protected readonly ContainerRuntime Layer;           // this dialog's "sheet"
    protected readonly List<MenuButton> Buttons = new();

    protected int Selected;             // index of the selected button
    protected bool SelectionVisible;    // false until the player uses the keyboard or hovers a button
    protected int Columns = 1;          // buttons per row (2 = grid, Up/Down jump a whole row)
    protected float DeltaTime;          // seconds since the last frame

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

    /// <summary>Adds a "bar" button (centered text, white when selected).</summary>
    public MenuButton AddBar(string text, int x, int y, int width, Action onClick) =>
        Add(new MenuButton(Layer, new Rectangle(x, y, width, 16), text, true, onClick));

    protected MenuButton Add(MenuButton button)
    {
        Buttons.Add(button);
        return button;
    }

    public virtual void Open()
    {
        Selected = 0;
        SelectionVisible = false;
        _lastMouse = Ui.MousePoint;
        _keys = Keyboard.GetState(); // keys that are still held down must not count as new presses
        Layer.Visible = true;
        Refresh(0f);
    }

    public void Hide() => Layer.Visible = false;

    /// <summary>Call every frame while this dialog is showing.</summary>
    public void Update(float seconds)
    {
        if (Ui.IsClosed) return;

        KeyboardState previous = _keys;
        _keys = Keyboard.GetState();
        bool Pressed(Keys key) => _keys.IsKeyDown(key) && previous.IsKeyUp(key);

        if (Pressed(Keys.Tab))
        {
            SelectionVisible = true;
            Move(_keys.IsKeyDown(Keys.LeftShift) ? -1 : 1);
        }
        if (Pressed(Keys.Down)) { SelectionVisible = true; Move(Columns); }
        if (Pressed(Keys.Up)) { SelectionVisible = true; Move(-Columns); }
        if ((Pressed(Keys.Right) && Side(1)) || (Pressed(Keys.Left) && Side(-1))) SelectionVisible = true;
        if (Pressed(Keys.Back)) Typed('\b');

        if (Ui.IsClosed) return; // Typed() may have closed the menu

        if (Pressed(Keys.Enter)) PressSelected();
        else Refresh(seconds);
    }

    /// <summary>A typed character. '\b' means Backspace.</summary>
    public virtual void Typed(char c) { }

    protected virtual void PressSelected() => Buttons[Selected].Press();

    /// <summary>Update texts and visibility. Runs every frame before the buttons are animated.</summary>
    protected virtual void UpdateContent() { }

    /// <summary>Left (-1) or Right (+1). Returns true if something happened.</summary>
    protected virtual bool Side(int direction)
    {
        if (Columns <= 1) return false;
        Move(direction);
        return true;
    }

    /// <summary>Moves the selection by <paramref name="step"/>, skipping hidden buttons.</summary>
    protected virtual void Move(int step)
    {
        for (int attempt = 0; attempt < Buttons.Count; attempt++)
        {
            Selected = (Selected + step + Buttons.Count) % Buttons.Count;
            if (Buttons[Selected].Visible) return;
        }
    }

    private void Refresh(float seconds)
    {
        DeltaTime = seconds;
        UpdateContent();

        bool mouseMoved = Ui.MousePoint != _lastMouse; // only a moving mouse may change the selection
        _lastMouse = Ui.MousePoint;

        bool overAny = false;
        for (int i = 0; i < Buttons.Count; i++)
        {
            bool hovered = Buttons[i].Animate(seconds, Ui, SelectionVisible && i == Selected);
            overAny |= hovered;

            if (hovered && mouseMoved)
            {
                Selected = i;
                SelectionVisible = true;
            }
        }

        Mouse.SetCursor(overAny ? MouseCursor.Hand : MouseCursor.Arrow);
    }
}