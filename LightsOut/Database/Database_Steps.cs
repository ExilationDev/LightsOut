using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens;

// The second half of MainMenuScreen: what happens after each choice.
public sealed partial class MainMenuScreen
{
    // ============================================================ typing
    // Sends every typed letter to the dialog that is on the screen.
    private void OnTyped(object sender, TextInputEventArgs e) =>
        _current?.Typed(e.Character < ' ' ? '\0' : e.Character);

    // ============================================================ coming from "New Game"
    // If this has a name, the menu jumps straight to "New Save File" of that database.
    public string StartDatabase;

    // Game1 calls this every frame. It waits until the menu is ready, then runs only once.
    public void GoToStartDatabase()
    {
        if (string.IsNullOrEmpty(StartDatabase) || _current == null) return;

        string database = StartDatabase;
        StartDatabase = null;
        if (!SaveStorage.IsValidDatabase(database)) return; // the database is gone: stay on the database list

        _saves.FromNewGame = true; // no "Back", only "Back To Main Menu" (set BEFORE the screen opens)
        ChooseDatabase(database);
    }

    // ============================================================ showing dialogs
    // Replace the dialog on the screen with another one.
    private void ShowDialog(Dialog dialog)
    {
        _current?.Hide();
        _current = dialog;
        dialog.Open();
    }

    // Show "Checking database..." and run the action when the bar is full.
    private void ShowLoading(string label, Action then)
    {
        _loading.Set(label, then);
        ShowDialog(_loading);
    }

    // ============================================================ choosing
    // A database was picked (null = it cannot be used).
    private void ChooseDatabase(string database)
    {
        if (database == null)
        {
            if (_current != _databases) ShowDialog(_databases); // we came from the loading bar
            _databases.Message = "Can't use that database.";
            return;
        }

        _changingDatabase = false;
        _changingSave = false;
        _databases.EmptyText = "No database exist";
        _database = database;
        _saves.Title = "Database: " + database;
        ShowDialog(_saves);
    }

    // A save file was picked: show the main dialog.
    private void ShowMainDialog(SaveData save)
    {
        _changingSave = false;
        _save = save;
        _saves.FromNewGame = false; // normal "Back" again
        _current.Hide();
        _current = _main;
        _main.Open("Database: " + _database + "\nSave File: " + save.Name);
    }

    // ============================================================ deleting a database
    // The "x" was pressed: ask first.
    private void AskDeleteDatabase(string database, Dialog back)
    {
        _dbToDelete = database;
        _confirmBack = back; // where to go if the answer is "No"
        int count = SaveStorage.ListSaves(database).Length;
        _confirmDb.Message = "Delete this database?\n" + database + "\n" + count + " save file(s) inside";
        ShowDialog(_confirmDb);
    }

    // The answer was "Yes": delete it and go back to the list.
    private void DeleteDatabaseNow()
    {
        bool deleted = SaveStorage.DeleteDatabase(_dbToDelete);
        ShowDialog(_databases);
        if (!deleted) _databases.Message = "Can't delete that database.";
    }

    // ============================================================ leaving the file menu
    // "Apply": remember the choice for the game, close this menu, tell Game1.
    private void Play()
    {
        GameSession.DatabaseName = _database;
        GameSession.SaveName = _save.Name;
        GameSession.Seed = _save.Seed;
        GameSession.Difficulty = _save.Difficulty;
        CloseMenu(); // otherwise the menu would stay on top of the game
        OnNewGame?.Invoke();
    }

    // "Back To Main Menu": close this menu and tell Game1 to show the art main menu.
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