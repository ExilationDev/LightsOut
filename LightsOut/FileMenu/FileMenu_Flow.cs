using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens;

// what happens after each choice
public sealed partial class FileMenu_Screen
{
    private void OnTyped(object sender, TextInputEventArgs e)
    {
        char letter = e.Character < ' ' ? '\0' : e.Character;
        _current?.Typed(letter);
    }

    // ---------------- showing dialogs
    private void ShowDialog(Dialog dialog)
    {
        _current?.Hide();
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
                _message.Set("Load Game", "No save data found");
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
    // Load: the save file and its save state are read.
    // New Game: the file is kept but its save state is replaced (asks first if there is progress to lose)
    private void LoadSave(string name)
    {
        _chosenSave = SaveStorage.Load(name);

        if (Page != MenuPage.NewGameSaves) ShowLoading("Loading save file");
        else if (_chosenSave.Progress == null) StartOver();
        else AskStartOver();
    }

    private void AskStartOver()
    {
        _confirm.Set("Start over on " + _chosenSave.Name + "?", "Its saved progress is replaced.", "Yes, start over", StartOver, ShowSavePicker);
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
        _confirm.Set("Rename " + _nameToEdit + "?", "New name : " + finalName, "Yes, rename", RenameSave, ShowRename);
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
        _confirm.Set("Delete " + name + "?", "This cannot be undone.", "Yes, delete", DeleteSave, ShowSavePicker);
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