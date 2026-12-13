using System;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

/// <summary>
/// The database / save-file menu. Flow:
///   databases -> save files (or create a new one) -> "Apply" page -> OnApplied
/// This file builds the dialogs. MenuSteps.cs holds the navigation between them.
/// GumMenuController updates this screen by hand and draws it (it is not added to the ScreenManager).
/// </summary>
public sealed partial class MainMenuScreen : GameScreen
{
    /// <summary>Runs when the player presses "Apply".</summary>
    public Action OnApplied;

    /// <summary>Runs when the player leaves the database list. When null, the database list has no Back button.</summary>
    public Action OnBack;

    private MenuUI _ui;
    private PickerDialog _databases, _saves;
    private NewSaveDialog _newSave;
    private OptionsDialog _options;             // created the first time "Advanced Settings" is clicked
    private LoadingDialog _loading;
    private ConfirmDialog _confirmDeleteDatabase;
    private MainDialog _main;
    private Dialog _current;                    // the dialog on screen, null when the menu is closed
    private Dialog _confirmBack;                // where "No" returns to after "Delete this database?"
    private string _database, _newSaveName, _databaseToDelete;
    private SaveData _save;

    public MainMenuScreen(Game game) : base(game) { }

    public override void LoadContent()
    {
        _ui = new MenuUI(GraphicsDevice);
        _ui.Update();

        _databases = BuildDatabasePicker();
        _saves = BuildSavePicker();
        _newSave = BuildNewSaveDialog();
        _confirmDeleteDatabase = new ConfirmDialog(_ui, yes: DeleteDatabaseNow, no: () => Open(_confirmBack));
        _loading = new LoadingDialog(_ui);
        _main = new MainDialog(_ui,
            apply: Apply,
            changeSave: () => Open(_saves),
            changeDatabase: () => Open(_databases),
            delete: DeleteCurrentSave);

        Game.Window.TextInput += OnTextInput;
        Open(_databases);
    }

    public override void Update(GameTime gameTime)
    {
        if (_current == null) return;

        _ui.Update();
        _current.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    // GumMenuController draws the Gum elements on top of this.
    public override void Draw(GameTime gameTime) => GraphicsDevice.Clear(Color.Black);

    public override void UnloadContent() => CloseMenu();

    // ------------------------------------------------------------------ dialog setup

    private PickerDialog BuildDatabasePicker() =>
        new PickerDialog(_ui, "New Database :", "Data", deletable: true)
        {
            EmptyText = "No database exist",
            Items = SaveStorage.ListDatabases,
            Create = name => ChooseDatabase(SaveStorage.CreateDatabase(name)),
            Pick = name =>
            {
                string database = SaveStorage.IsValidDatabase(name) ? name : null;
                RunWithLoading("Checking database", () => ChooseDatabase(database));
            },
            DeleteItem = name => AskDeleteDatabase(name, _databases),
            Back = OnBack == null ? null : (Action)(() => OnBack())
        };

    private PickerDialog BuildSavePicker() =>
        new PickerDialog(_ui, "New Save File :", "Save")
        {
            UseViewButton = true,
            Items = () => SaveStorage.ListSaves(_database),
            Create = name =>
            {
                _newSaveName = name;
                Open(_newSave);
            },
            Pick = name =>
            {
                SaveData save = SaveStorage.Load(_database, name);
                RunWithLoading("Loading save file", () => ShowMain(save));
            },
            Back = () => Open(_databases)
        };

    private NewSaveDialog BuildNewSaveDialog() =>
        new NewSaveDialog(_ui)
        {
            Create = (seed, difficulty) => ShowMain(SaveStorage.Create(_database, _newSaveName, seed, difficulty)),
            Back = () => Open(_saves),
            Advanced = () =>
            {
                _options ??= new OptionsDialog(_ui) { Back = () => Open(_newSave) };
                _newSave.Keep = true; // keep the typed seed and difficulty when coming back
                Open(_options);
            }
        };
}