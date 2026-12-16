using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

// the file menu screen: pick a save or make a new one (seed / difficulty)
// partial class, the rest (what happens after each choice) is in FileMenu_Flow.cs
public sealed partial class FileMenu_Screen : GameScreen
{
    // Game1 sets these
    public Action OnNewGame;
    public Action OnBackToMainMenu;
    public bool ShowBackButton = true; // false = first file menu at game start (no Back to Main Menu)

    // the dialogs
    private MenuUI _ui;
    private PickerDialog _saves;
    private NewSaveDialog _newSave;
    private OptionsDialog _options;
    private LoadingDialog _loading;
    private ConfirmDialog _confirm;

    // current state
    private Dialog _current;
    private string _newName;

    public FileMenu_Screen(Game game) : base(game) { }

    // creates all dialogs and shows the save picker first
    public override void LoadContent()
    {
        _ui = new MenuUI(GraphicsDevice);
        _ui.Update();

        BuildSavePicker();
        BuildNewSaveDialog();
        BuildOptionsDialog();
        _loading = new LoadingDialog(_ui);
        _confirm = new ConfirmDialog(_ui);

        Game.Window.TextInput += OnTyped;
        ShowDialog(_saves);
    }

    private void BuildSavePicker()
    {
        _saves = new PickerDialog(_ui, "New Save File :", "Save")
        {
            Items = SaveStorage.ListSaves,
            Details = SaveStorage.GetInfo,
            ShowBack = ShowBackButton,
            Create = name => { _newName = name; ShowDialog(_newSave); },
            Pick = name =>
            {
                SaveData save = SaveStorage.Load(name);
                ShowLoading("Loading save file", () => Start(save));
            },
            Delete = AskDelete,
            Back = LeaveToMainMenu
        };
    }

    private void BuildNewSaveDialog()
    {
        _newSave = new NewSaveDialog(_ui)
        {
            Create = (seed, difficulty) =>
            {
                SaveData save = SaveStorage.Create(_newName, seed, difficulty);
                ShowLoading("Creating save file", () => Start(save));
            },
            Back = () => ShowDialog(_saves),
            Advanced = () => ShowDialog(_options)
        };
    }

    private void BuildOptionsDialog()
    {
        _options = new OptionsDialog(_ui)
        {
            Back = () =>
            {
                _newSave.Keep = true; // keep what was typed
                ShowDialog(_newSave);
            }
        };
    }

    public override void Update(GameTime gameTime)
    {
        if (_current == null) return;
        _ui.Update();
        _current.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    // just a black background, Game1 draws gum on top
    public override void Draw(GameTime gameTime) => GraphicsDevice.Clear(Color.Black);

    public override void UnloadContent() => CloseMenu();
}