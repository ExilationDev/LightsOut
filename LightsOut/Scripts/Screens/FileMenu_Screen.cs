using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

// the popup the file menu opens on
//   Saves        = pick a save file (game start, or Load Game)
//   NewGameSaves = pick or create a save file for a new game (its save state is replaced)
public enum MenuPage { Saves, NewGameSaves, Options, NewGame, NoSaves, Quit }

// File menu: pick a save or make a new one. The main menu also opens its popups here
// (Options, New Game, No saves found, Quit) so they all look the same. The rest is in FileMenu_Flow.cs
// Game1 calls GumUI.Update/Draw. This screen only builds the dialogs (Gum elements) and updates the open one.
public sealed partial class FileMenu_Screen : GameScreen
{
    // set by Game1
    public Action OnNewGame, OnBackToMainMenu, OnConfirm; // save picked / back / "Yes" on a popup
    public bool ShowBackButton = true;                    // false at game start
    public MenuPage Page;                                 // the popup that opens first

    private MenuUI _ui;
    private PickerDialog _saves;
    private NewSaveDialog _newSave;
    private OptionsDialog _options;
    private LoadingDialog _loading;
    private ConfirmDialog _confirm;
    private MessageDialog _message;
    private RenameDialog _rename;
    private Dialog _current;
    private string _newName;
    private string _nameToDelete;
    private string _nameToEdit, _renameTo;
    private SaveData _chosenSave;

    public FileMenu_Screen(Game game) : base(game) { }

    public override void LoadContent()
    {
        _ui = new MenuUI(GraphicsDevice);
        _ui.Update();

        BuildSavePicker();
        BuildNewSaveDialog();
        BuildOptionsDialog();

        _loading = new LoadingDialog(_ui);
        _confirm = new ConfirmDialog(_ui);
        _message = new MessageDialog(_ui) { Back = LeaveToMainMenu };
        _rename = new RenameDialog(_ui) { Rename = AskRenameConfirm, Back = ShowSavePicker };

        Game.Window.TextInput += OnTyped;
        ShowFirstDialog();
    }

    private void BuildSavePicker()
    {
        _saves = new PickerDialog(_ui, "New Save File :", "Save")
        {
            Items = SaveStorage.ListSaves,
            Details = SaveStorage.GetInfo,
            ShowBack = ShowBackButton,
            Create = AskNewSaveSettings,
            Pick = LoadSave,
            Edit = AskRename,
            Delete = AskDelete,
            Back = LeaveToMainMenu
        };
    }

    private void BuildNewSaveDialog()
    {
        _newSave = new NewSaveDialog(_ui)
        {
            Create = CreateSave,
            Back = ShowSavePicker
        };
    }

    private void BuildOptionsDialog()
    {
        _options = new OptionsDialog(_ui)
        {
            Back = LeaveToMainMenu
        };
    }

    // the popups of the main menu close with Esc (Esc is also what opens the Quit popup)
    private bool IsMainMenuPopup
    {
        get { return Page != MenuPage.Saves && Page != MenuPage.NewGameSaves; }
    }

    public override void Update(GameTime gameTime)
    {
        if (_current == null) return;

        if (IsMainMenuPopup && Game1.KeyboardStateExtended.WasKeyPressed(Keys.Escape))
        {
            LeaveToMainMenu();
            return;
        }

        _ui.Update();
        _current.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    // Game1 draws Gum on top
    public override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
    }

    public override void UnloadContent()
    {
        CloseMenu();
    }
}