using System;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens.File_menu;

// the pause menu inside the game, same look as the file menu
// Resume / Options (volume sliders) / End Run (asks first, then deletes the save and ends the run)
// GameplayScreen opens it with Esc and stops the game while IsOpen
public class PauseMenu
{
    public bool IsOpen => _current != null;

    private readonly Game _game;
    private readonly Action _endRun;

    private MenuUI _ui;
    private PauseDialog _main;
    private OptionsDialog _options;
    private ConfirmDialog _confirm;
    private Dialog _current;

    public PauseMenu(Game game, Action endRun)
    {
        _game = game;
        _endRun = endRun;
    }

    // built fresh every time so the zoom it saves is the one the game has right now
    public void Open()
    {
        if (IsOpen) return;
        Console.WriteLine("[PauseMenu] opening");

        try { Build(); }
        catch (Exception error)
        {
            Console.WriteLine("[PauseMenu] could not open: " + error);
            _current = null;
            _game.Window.TextInput -= OnTyped;
            _ui?.Close();   // don't leave an empty black panel on screen
            _game.IsMouseVisible = false;
        }
    }

    private void Build()
    {
        _ui = new MenuUI(_game.GraphicsDevice);
        _ui.Update();

        _main = new PauseDialog(_ui)
        {
            Resume = Close,
            Options = () => ShowDialog(_options),
            EndRun = AskEndRun
        };
        _options = new OptionsDialog(_ui) { Back = () => ShowDialog(_main) };
        _confirm = new ConfirmDialog(_ui);

        _game.Window.TextInput += OnTyped;
        _game.IsMouseVisible = true;
        ShowDialog(_main);
    }

    // removes the panel and puts the zoom and the mouse back
    public void Close()
    {
        if (_current == null) return;

        _current = null;
        _game.Window.TextInput -= OnTyped;
        _ui.Close();
        _game.IsMouseVisible = false;
    }

    public void Update(float seconds)
    {
        if (_current == null) return;

        _ui.Update();
        _current.Update(seconds);
    }

    // End Run: ask first. Yes = delete the save file, close the menu and tell the game the run is over
    private void AskEndRun()
    {
        string save = GameSession.SaveName;
        _confirm.Set("End run? Deletes " + save, () =>
        {
            if (save != "") SaveStorage.Delete(save);
            GameSession.SaveName = "";
            Close();
            _endRun?.Invoke();
        }, () => ShowDialog(_main));
        ShowDialog(_confirm);
    }

    private void ShowDialog(Dialog dialog)
    {
        _current?.Hide();
        _current = dialog;
        dialog.Open();
    }

    private void OnTyped(object sender, TextInputEventArgs e) =>
        _current?.Typed(e.Character < ' ' ? '\0' : e.Character);
}

// the buttons of the pause menu
public class PauseDialog : Dialog
{
    public Action Resume, Options, EndRun;

    public override Point PanelSize => new Point(200, 104);

    public PauseDialog(MenuUI ui) : base(ui)
    {
        Message = "Paused";

        // order = keyboard order
        AddBar("Resume", 20, 30, 160, () => Resume?.Invoke());
        AddBar("Options", 20, 52, 160, () => Options?.Invoke());
        AddBar("End Run", 20, 74, 160, () => EndRun?.Invoke());
    }
}