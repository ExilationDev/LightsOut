using System;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens.File_menu;

// The pause menu inside the game, same look as the file menu.
// Resume / Options (volume sliders) / Save and Quit.
// GameplayScreen opens it with Esc and stops the game while IsOpen.
public class PauseMenu
{
    public bool IsOpen { get { return _current != null; } }

    private readonly Game _game;
    private readonly Action _quit;

    private MenuUI _ui;
    private PauseDialog _main;
    private OptionsDialog _options;
    private Dialog _current;

    public PauseMenu(Game game, Action quit)
    {
        _game = game;
        _quit = quit;
    }

    // Built fresh every time, so it matches the game's current zoom.
    public void Open()
    {
        if (IsOpen) return;

        try
        {
            Build();
        }
        catch (Exception error)
        {
            Console.WriteLine("[PauseMenu] could not open: " + error);
            Close();
        }
    }

    private void Build()
    {
        _ui = new MenuUI(_game.GraphicsDevice);
        _ui.Update();

        // each button gets a normal method (no lambdas)
        _main = new PauseDialog(_ui);
        _main.Resume = Close;
        _main.Options = ShowOptions;
        _main.SaveAndQuit = SaveThenQuit;

        _options = new OptionsDialog(_ui);
        _options.Back = ShowMain;

        _game.Window.TextInput += OnTyped;
        _game.IsMouseVisible = true;
        ShowDialog(_main);
    }

    // Removes the panel and puts the mouse back.
    public void Close()
    {
        _current = null;
        _game.Window.TextInput -= OnTyped;
        _game.IsMouseVisible = false;

        if (_ui != null)
        {
            _ui.Close();
            _ui = null;
        }
    }

    public void Update(float seconds)
    {
        if (_current == null) return;

        _ui.Update();
        _current.Update(seconds);
    }

    // Save and Quit: replaces the current save file, closes the menu, leaves gameplay.
    private void SaveThenQuit()
    {
        GameSession.SaveNow();
        Close();

        if (_quit != null) _quit();
    }

    private void ShowMain()
    {
        ShowDialog(_main);
    }

    private void ShowOptions()
    {
        ShowDialog(_options);
    }

    private void ShowDialog(Dialog dialog)
    {
        if (_current != null) _current.Hide();

        _current = dialog;
        dialog.Open();
    }

    private void OnTyped(object sender, TextInputEventArgs e)
    {
        if (_current == null) return;

        char typed = e.Character;
        if (typed < ' ') typed = '\0';   // ignore control keys
        _current.Typed(typed);
    }
}

// The buttons of the pause menu.
public class PauseDialog : Dialog
{
    public Action Resume;
    public Action Options;
    public Action SaveAndQuit;

    public override Point PanelSize { get { return new Point(200, 104); } }

    public PauseDialog(MenuUI ui) : base(ui)
    {
        Message = "Paused";

        // order = keyboard order
        AddBar("Resume", 20, 30, 160, OnResume);
        AddBar("Options", 20, 52, 160, OnOptions);
        AddBar("Save and Quit", 20, 74, 160, OnSaveAndQuit);
    }

    private void OnResume() { if (Resume != null) Resume(); }
    private void OnOptions() { if (Options != null) Options(); }
    private void OnSaveAndQuit() { if (SaveAndQuit != null) SaveAndQuit(); }
}