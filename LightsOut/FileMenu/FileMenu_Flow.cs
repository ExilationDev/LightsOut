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

    private void ShowSavePicker()
    {
        ShowDialog(_saves);
    }

    private void ShowOptions()
    {
        ShowDialog(_options);
    }

    private void ReturnToNewSave()
    {
        _newSave.Keep = true; // keep what was typed
        ShowDialog(_newSave);
    }

    private void AskNewSaveSettings(string name)
    {
        _newName = name;
        ShowDialog(_newSave);
    }

    // ---------------- load / create
    private void LoadSave(string name)
    {
        _chosenSave = SaveStorage.Load(name);
        ShowLoading("Loading save file");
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

    // ---------------- delete
    private void AskDelete(string name)
    {
        _nameToDelete = name;
        _confirm.Set("Delete " + name + "?", DeleteSave, ShowSavePicker);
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
