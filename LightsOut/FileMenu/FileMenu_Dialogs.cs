using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// base class of every file menu screen. Tab/arrows move, Enter presses, mouse works too
// Gum has no "dialog", this is our own class: one dialog = one ContainerRuntime layer inside the panel
// (Open shows the layer, Hide hides it) + the buttons on it
public class Dialog
{
    protected const int Forward = 1;
    protected const int Backward = -1;
    protected const char Backspace = '\b';

    private const int BarHeight = 16;
    private const int MessageX = 16;
    private const int MessageStartY = 8;
    private const float RepeatDelay = 0.4f;  // hold this long before Backspace repeats
    private const float RepeatRate = 0.05f;  // then erase one letter this often

    protected readonly MenuUI Ui;
    protected readonly ContainerRuntime Layer;
    protected readonly List<MenuButton> Buttons = new(); // keyboard order
    protected int Field;       // which button is selected
    protected int Columns = 1; // buttons per row
    protected float Seconds;   // last frame time
    protected bool Active;     // false = nothing selected yet

    private readonly TextRuntime _message;
    private KeyboardState _keys;
    private Vector2 _lastMouse;
    private bool _holdingBackspace;
    private float _repeatTimer;

    public string Message
    {
        set { _message.Text = value; }
    }

    protected int MessageY
    {
        set { _message.Y = value; }
    }

    public Dialog(MenuUI ui)
    {
        Ui = ui;
        Layer = ui.AddLayer();
        Layer.Visible = false;
        _message = MenuUI.AddText(Layer, "", MessageX, MessageStartY);
    }

    // ------------------------------------------------------------ adding buttons
    public MenuButton AddBar(string text, int x, int y, int width, Action onClick)
    {
        Rectangle area = new Rectangle(x, y, width, BarHeight);
        return Add(new MenuButton(Layer, area, text, true, onClick));
    }

    protected MenuButton Add(MenuButton button)
    {
        Buttons.Add(button);
        return button;
    }

    // ------------------------------------------------------------ open / close
    // panel size, override for smaller popups
    public virtual Point PanelSize
    {
        get { return new Point(MenuUI.DefaultWidth, MenuUI.DefaultHeight); }
    }

    public virtual void Open()
    {
        Ui.SetPanelSize(PanelSize.X, PanelSize.Y);
        Field = 0;
        Active = false;
        _lastMouse = Ui.MousePoint;
        _keys = Keyboard.GetState(); // so held keys don't count again
        _holdingBackspace = false;
        Layer.Visible = true;
        Refresh(0);
    }

    public void Hide()
    {
        Layer.Visible = false;
    }

    // ------------------------------------------------------------ every frame
    public void Update(float seconds)
    {
        KeyboardState before = _keys;
        _keys = Keyboard.GetState();

        HandleMoveKeys(before);
        HandleBackspace(before, seconds);

        if (JustPressed(Keys.Enter, before)) Enter();
        else Refresh(seconds);
    }

    private bool JustPressed(Keys key, KeyboardState before)
    {
        return _keys.IsKeyDown(key) && before.IsKeyUp(key);
    }

    // press = once, hold = repeat
    private void HandleBackspace(KeyboardState before, float seconds)
    {
        if (JustPressed(Keys.Back, before))
        {
            _holdingBackspace = true;
            _repeatTimer = RepeatDelay;
            Typed(Backspace);
        }
        else if (_keys.IsKeyUp(Keys.Back))
        {
            _holdingBackspace = false;
        }
        else if (_holdingBackspace)
        {
            _repeatTimer -= seconds;
            if (_repeatTimer <= 0)
            {
                _repeatTimer = RepeatRate;
                BackspaceHeld();
            }
        }
    }

    private void HandleMoveKeys(KeyboardState before)
    {
        if (JustPressed(Keys.Tab, before))
        {
            if (_keys.IsKeyDown(Keys.LeftShift)) SelectNext(Backward);
            else SelectNext(Forward);
        }

        if (JustPressed(Keys.Down, before)) SelectNext(Columns);
        if (JustPressed(Keys.Up, before)) SelectNext(-Columns);

        bool rightWorked = JustPressed(Keys.Right, before) && Side(Forward);
        bool leftWorked = JustPressed(Keys.Left, before) && Side(Backward);
        if (rightWorked || leftWorked) Active = true;
    }

    private void SelectNext(int step)
    {
        Active = true;
        Move(step);
    }

    // update texts then animate all buttons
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

            if (mouseIsOver && mouseMoved)
            {
                Field = i;
                Active = true;
            }
        }
        Mouse.SetCursor(mouseOverAButton ? MouseCursor.Hand : MouseCursor.Arrow);
    }

    // ------------------------------------------------------------ child dialogs override these
    public virtual void Typed(char letter) { }   // Backspace = '\b'
    protected virtual void BackspaceHeld() { }   // only text boxes use this

    protected virtual void Enter()
    {
        Buttons[Field].Press();
    }

    protected virtual void Show() { }            // refresh texts every frame

    // Left (Backward) / Right (Forward), true if it did something
    protected virtual bool Side(int direction)
    {
        if (Columns <= 1) return false;
        Move(direction);
        return true;
    }

    // go to next button, skip hidden ones
    protected virtual void Move(int step)
    {
        do Field = (Field + step + Buttons.Count) % Buttons.Count;
        while (!Buttons[Field].Visible);
    }
}