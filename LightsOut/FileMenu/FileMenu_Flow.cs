using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens;

// Second half of MainMenuScreen: what happens after each choice.
public sealed partial class FileMenu_Screen
{
    // ============================================================ typing
    private void OnTyped(object sender, TextInputEventArgs e) =>
        _current?.Typed(e.Character < ' ' ? '\0' : e.Character);

    // ============================================================ coming from New Game
    // If set, jumps straight to "New Save File" of that database
    public string StartDatabase;

    // Game1 calls this every frame, it runs once when the menu is ready
    public void GoToStartDatabase()
    {
        if (string.IsNullOrEmpty(StartDatabase) || _current == null) return;

        string database = StartDatabase;
        StartDatabase = null;
        if (!SaveStorage.IsValidDatabase(database)) return; // database is gone

        _saves.FromNewGame = true; // set BEFORE the screen opens
        ChooseDatabase(database);
    }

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

    // ============================================================ choosing
    // null = the database can't be used
    private void ChooseDatabase(string database)
    {
        if (database == null)
        {
            if (_current != _databases) ShowDialog(_databases);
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

    private void ShowMainDialog(SaveData save)
    {
        _changingSave = false;
        _save = save;
        _saves.FromNewGame = false;
        _current.Hide();
        _current = _main;
        _main.Open("Database: " + _database + "\nSave File: " + save.Name);
    }

    // ============================================================ deleting a database
    private void AskDeleteDatabase(string database, Dialog back)
    {
        _dbToDelete = database;
        _confirmBack = back;
        int count = SaveStorage.ListSaves(database).Length;
        _confirmDb.Message = "Delete this database?\n" + database + "\n" + count + " save file(s) inside";
        ShowDialog(_confirmDb);
    }

    private void DeleteDatabaseNow()
    {
        bool deleted = SaveStorage.DeleteDatabase(_dbToDelete);
        ShowDialog(_databases);
        if (!deleted) _databases.Message = "Can't delete that database.";
    }

    // ============================================================ leaving
    // Apply: save the choice, close the menu, tell Game1
    private void Play()
    {
        GameSession.DatabaseName = _database;
        GameSession.SaveName = _save.Name;
        GameSession.Seed = _save.Seed;
        GameSession.Difficulty = _save.Difficulty;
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