using System;
using LightsOut.Game_Data;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

// File menu: pick a save or make a new one. The rest is in FileMenu_Flow.cs
public sealed partial class FileMenu_Screen : GameScreen
{
    // set by Game1
    public Action OnNewGame, OnBackToMainMenu;
    public bool ShowBackButton = true; // false at game start

    private MenuUI _ui;
    private PickerDialog _saves;
    private NewSaveDialog _newSave;
    private OptionsDialog _options;
    private LoadingDialog _loading;
    private ConfirmDialog _confirm;
    private Dialog _current;
    private string _newName;
    private string _nameToDelete;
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
            Create = AskNewSaveSettings,
            Pick = LoadSave,
            Delete = AskDelete,
            Back = LeaveToMainMenu
        };
    }

    private void BuildNewSaveDialog()
    {
        _newSave = new NewSaveDialog(_ui)
        {
            Create = CreateSave,
            Back = ShowSavePicker,
            Advanced = ShowOptions
        };
    }

    private void BuildOptionsDialog()
    {
        _options = new OptionsDialog(_ui)
        {
            Back = ReturnToNewSave
        };
    }

    public override void Update(GameTime gameTime)
    {
        if (_current == null) return;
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
