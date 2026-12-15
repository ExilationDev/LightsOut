using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// base class for every file menu screen (keyboard + mouse handling)
public class Dialog
{
    protected readonly MenuUI Ui;
    protected readonly ContainerRuntime Layer;
    protected readonly List<MenuButton> Buttons = new(); // order = keyboard order
    protected int Field;       // which button is selected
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

    public MenuButton AddBar(string text, int x, int y, int width, Action onClick) =>
        Add(new MenuButton(Layer, new Rectangle(x, y, width, 16), text, true, onClick));

    protected MenuButton Add(MenuButton button)
    {
        Buttons.Add(button);
        return button;
    }

    // panel size, override for a smaller popup
    public virtual Point PanelSize => new Point(300, 132);

    public virtual void Open()
    {
        Ui.SetPanelSize(PanelSize.X, PanelSize.Y);
        Field = 0;
        Active = false;
        _lastMouse = Ui.MousePoint;
        _keys = Keyboard.GetState(); // so held keys don't count again
        Layer.Visible = true;
        Refresh(0);
    }

    public void Hide() => Layer.Visible = false;

    public void Update(float seconds)
    {
        KeyboardState before = _keys;
        _keys = Keyboard.GetState();

        HandleMoveKeys(before);
        if (JustPressed(Keys.Back, before)) Typed('\b');

        if (JustPressed(Keys.Enter, before)) Enter();
        else Refresh(seconds);
    }

    // true only on the frame the key goes down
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

    // updates texts then animates all buttons
    private void Refresh(float seconds)
    {
        Seconds = seconds;
        Show();

        bool mouseMoved = Ui.MousePoint != _lastMouse; // only a moving mouse steals the selection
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

    // child dialogs override these
    public virtual void Typed(char letter) { }
    protected virtual void Enter() => Buttons[Field].Press();
    protected virtual void Show() { }

    // left (-1) / right (+1), true if something happened
    protected virtual bool Side(int direction)
    {
        if (Columns <= 1) return false;
        Move(direction);
        return true;
    }

    // go to the next visible button
    protected virtual void Move(int step)
    {
        do Field = (Field + step + Buttons.Count) % Buttons.Count;
        while (!Buttons[Field].Visible);
    }
}