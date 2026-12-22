using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens;

// what happens after each choice
public sealed partial class FileMenu_Screen
{
    private void OnTyped(object sender, TextInputEventArgs e)
    {
        char letter = e.Character < ' ' ? '\0' : e.Character;
        if (_current != null) _current.Typed(letter);
    }

    // ---------------- showing dialogs
    private void ShowDialog(Dialog dialog)
    {
        if (_current != null) _current.Hide();
        _current = dialog;
        dialog.Open();
    }

    // the main menu opens one of these popups, the start of the game opens the save picker
    private void ShowFirstDialog()
    {
        switch (Page)
        {
            case MenuPage.Options:
                ShowOptions();
                break;
            case MenuPage.NewGame:
                AskPopup("Start a new game?", "Begin a new run");
                break;
            case MenuPage.Quit:
                AskPopup("Are you sure you want to quit?", "");
                break;
            case MenuPage.NoSaves:
                if (SaveStorage.HasDied(GameSession.SaveName)) _message.Set("You just died in that run.", "Create a new run.");
                else _message.Set("Load Game", "No save data found");
                ShowDialog(_message);
                break;
            default:
                ShowSavePicker();
                break;
        }
    }

    private void ShowSavePicker()
    {
        ShowDialog(_saves);
    }

    private void ShowOptions()
    {
        ShowDialog(_options);
    }

    private void AskNewSaveSettings(string name)
    {
        _newName = name;
        ShowDialog(_newSave);
    }

    // ---------------- main menu popups (New Game / Quit): No = back to the main menu, Yes = Game1 decides
    private void AskPopup(string message, string detail)
    {
        _confirm.Set(message, detail, "Yes", ConfirmPopup, LeaveToMainMenu);
        ShowDialog(_confirm);
    }

    private void ConfirmPopup()
    {
        CloseMenu();
        if (OnConfirm != null) OnConfirm();
    }

    // ---------------- load / create
    // an existing save is picked and kept as it is (from Load Game or New Game)
    // only a run where the player died can start over
    private void LoadSave(string name)
    {
        _chosenSave = SaveStorage.Load(name);

        if (SaveStorage.HasDied(name)) AskNewGame();
        else if (_chosenSave.Progress == null) StartOver(); // nothing saved yet
        else ShowLoading("Loading save file");
    }

    // the player died on this file: ask before making a new run
    private void AskNewGame()
    {
        _confirm.Set("You died here.", "Create a new game?", "Yes", StartOver, ShowSavePicker);
        ShowDialog(_confirm);
    }

    private void StartOver()
    {
        _chosenSave = SaveStorage.StartOver(_chosenSave.Name);
        ShowLoading("Creating save state");
    }

    private void CreateSave(int seed, Difficulty difficulty)
    {
        _chosenSave = SaveStorage.Create(_newName, seed, difficulty);
        ShowLoading("Creating save file");
    }

    private void ShowLoading(string label)
    {
        _loading.Set(label, StartChosenSave);
        ShowDialog(_loading);
    }

    private void StartChosenSave()
    {
        Start(_chosenSave);
    }

    // ---------------- rename: type the new name -> "are you sure?" -> rename
    private void AskRename(string name)
    {
        _nameToEdit = name;
        _rename.Set(name);
        ShowDialog(_rename);
    }

    private void AskRenameConfirm(string newName)
    {
        _renameTo = newName;
        string finalName = SaveStorage.FreeName(newName); // a taken name becomes Name(2)
        _confirm.Set("Rename " + _nameToEdit + "?", "New name : " + finalName, "Yes", RenameSave, ShowRename);
        ShowDialog(_confirm);
    }

    private void ShowRename()
    {
        ShowDialog(_rename); // what was typed stays
    }

    private void RenameSave()
    {
        string finalName = SaveStorage.Rename(_nameToEdit, _renameTo);
        if (GameSession.SaveName == _nameToEdit) GameSession.SaveName = finalName; // the loaded save keeps working
        ShowSavePicker();
    }

    // ---------------- delete
    private void AskDelete(string name)
    {
        _nameToDelete = name;
        _confirm.Set("Delete " + name + "?", "This cannot be undone.", "Yes", DeleteSave, ShowSavePicker);
        ShowDialog(_confirm);
    }

    private void DeleteSave()
    {
        SaveStorage.Delete(_nameToDelete);
        ShowSavePicker();
    }

    // a save was picked or created
    private void Start(SaveData save)
    {
        GameSession.SaveName = save.Name;
        GameSession.Seed = save.Seed;
        GameSession.Difficulty = save.Difficulty;
        GameSession.Progress = save.Progress;
        CloseMenu();
        if (OnNewGame != null) OnNewGame();
    }

    private void LeaveToMainMenu()
    {
        CloseMenu();
        if (OnBackToMainMenu != null) OnBackToMainMenu();
    }

    private void CloseMenu()
    {
        if (_current == null) return;
        _current = null;
        Game.Window.TextInput -= OnTyped;
        _ui.Close();
    }
}