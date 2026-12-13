using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens;

// Navigation between the dialogs: what happens after each choice.
public sealed partial class MainMenuScreen
{
    // Sends typed characters to the dialog on screen. Control keys (Backspace, Enter...) are
    // ignored here, because Dialog.Update already reads those from the keyboard.
    private void OnTextInput(object sender, TextInputEventArgs e) =>
        _current?.Typed(e.Character < ' ' ? '\0' : e.Character);

    /// <summary>Hides the current dialog and shows another one.</summary>
    private void Open(Dialog dialog)
    {
        _current?.Hide();
        _current = dialog;
        dialog.Open();
    }

    /// <summary>Shows a short loading bar, then runs <paramref name="then"/>.</summary>
    private void RunWithLoading(string label, Action then)
    {
        _loading.Start(label, then);
        Open(_loading);
    }

    /// <summary>A database was picked or created. A null database means it could not be used.</summary>
    private void ChooseDatabase(string database)
    {
        if (database == null)
        {
            if (_current != _databases) Open(_databases); // coming from the loading bar
            _databases.Message = "Can't use that database.";
            return;
        }

        _database = database;
        _saves.Title = "Database: " + database;
        Open(_saves);
    }

    /// <summary>A save was picked or created. A null save means the file could not be read or written.</summary>
    private void ShowMain(SaveData save)
    {
        if (save == null)
        {
            Open(_saves);
            _saves.Message = "Can't open that save file.";
            return;
        }

        _save = save;
        _current.Hide();
        _current = _main;
        _main.Open("Database: " + _database + "\nSave File: " + save.Name);
    }

    /// <summary>The "x" next to a database was clicked: ask first.</summary>
    private void AskDeleteDatabase(string database, Dialog backTo)
    {
        _databaseToDelete = database;
        _confirmBack = backTo; // "No" returns here
        int saveCount = SaveStorage.ListSaves(database).Length;
        _confirmDeleteDatabase.Message = "Delete this database?\n" + database + "\n" + saveCount + " save file(s) inside";
        Open(_confirmDeleteDatabase);
    }

    private void DeleteDatabaseNow()
    {
        bool deleted = SaveStorage.DeleteDatabase(_databaseToDelete);
        Open(_databases);
        if (!deleted) _databases.Message = "Can't delete that database.";
    }

    private void DeleteCurrentSave()
    {
        SaveStorage.Delete(_database, _save.Name);
        Open(_saves);
    }

    /// <summary>"Apply": remember the choice for the game, close the menu and tell the owner.</summary>
    private void Apply()
    {
        GameSession.DatabaseName = _database;
        GameSession.SaveName = _save.Name;
        GameSession.Seed = _save.Seed;
        GameSession.Difficulty = _save.Difficulty;

        CloseMenu(); // otherwise the panel would stay on top
        OnApplied?.Invoke();
    }

    private void CloseMenu()
    {
        if (_current == null) return;

        _current = null;
        Game.Window.TextInput -= OnTextInput;
        _ui.Close();
    }
}