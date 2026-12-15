using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens;

// Second half of FileMenu_Screen: what happens after each choice.
public sealed partial class FileMenu_Screen
{
    // ============================================================ typing
    private void OnTyped(object sender, TextInputEventArgs e) =>
        _current?.Typed(e.Character < ' ' ? '\0' : e.Character);

    // ============================================================ showing dialogs
    private void ShowDialog(Dialog dialog)
    {
        _current?.Hide();
        _current = dialog;
        dialog.Open();
    }

    private void ShowLoading(string label, Action then)
    {
        _loading.Set(label, then);
        ShowDialog(_loading);
    }

    // X beside a save: ask first, then delete the file and show the list again
    private void AskDelete(string name)
    {
        _confirm.Set("Delete " + name + "?", () =>
        {
            SaveStorage.Delete(name);
            ShowDialog(_saves);
        }, () => ShowDialog(_saves));
        ShowDialog(_confirm);
    }

    // ============================================================ leaving
    // A save was picked or created: remember it, close the menu, tell Game1
    private void Start(SaveData save)
    {
        GameSession.SaveName = save.Name;
        GameSession.Seed = save.Seed;
        GameSession.Difficulty = save.Difficulty;
        CloseMenu();
        OnNewGame?.Invoke();
    }

    private void LeaveToMainMenu()
    {
        CloseMenu();
        OnBackToMainMenu?.Invoke();
    }

    private void CloseMenu()
    {
        if (_current == null) return;
        _current = null;
        Game.Window.TextInput -= OnTyped;
        _ui.Close();
    }
}