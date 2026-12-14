using System;
using System.Linq;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

// The file menu: database -> save file -> main dialog -> Apply.
// Split in two files: this one (fields, building dialogs) and Database_Steps.cs (what happens after each choice).
public sealed partial class FileMenu_Screen : GameScreen
{
    // set by Game1
    public Action OnNewGame;
    public Action OnBackToMainMenu;

    // dialogs
    private MenuUI _ui;
    private PickerDialog _databases, _saves;
    private NewSaveDialog _newSave;
    private OptionsDialog _options;
    private LoadingDialog _loading;
    private ConfirmDialog _confirmDb;
    private MainDialog _main;

    // current state
    private Dialog _current;
    private Dialog _confirmBack;  // where "No" goes
    private string _database;
    private string _newName;
    private string _dbToDelete;
    private SaveData _save;
    private bool _changingDatabase; // list hides the database in use
    private bool _changingSave;     // list hides the save in use

    public FileMenu_Screen(Game game) : base(game) { }

    // ------------------------------------------------------------ build
    public override void LoadContent()
    {
        _ui = new MenuUI(GraphicsDevice);
        _ui.Update();

        BuildDatabasePicker();
        BuildSavePicker();
        _confirmDb = new ConfirmDialog(_ui, yes: DeleteDatabaseNow, no: () => ShowDialog(_confirmBack));
        BuildNewSaveDialog();
        BuildOptionsDialog();
        _loading = new LoadingDialog(_ui);
        BuildMainDialog();

        Game.Window.TextInput += OnTyped;
        ShowDialog(_databases);
    }

    private void BuildDatabasePicker()
    {
        _databases = new PickerDialog(_ui, "New Database :", "Data", deletable: true)
        {
            EmptyText = "No database exist",
            DeleteItem = name => AskDeleteDatabase(name, _databases),
            Items = () => _changingDatabase ? OtherDatabases() : SaveStorage.ListDatabases(),
            Back = () => { if (_changingDatabase) BackToMain(); },
            Create = name => ChooseDatabase(SaveStorage.CreateDatabase(name)),
            Pick = name =>
            {
                string database = SaveStorage.IsValidDatabase(name) ? name : null;
                ShowLoading("Checking database", () => ChooseDatabase(database));
            }
        };
    }

    private void BuildSavePicker()
    {
        _saves = new PickerDialog(_ui, "New Save File :", "Save")
        {
            Items = () => _changingSave ? OtherSaves() : SaveStorage.ListSaves(_database),
            Create = name => { _newName = name; ShowDialog(_newSave); },
            Pick = name =>
            {
                SaveData save = SaveStorage.Load(_database, name);
                ShowLoading("Loading save file", () => ShowMainDialog(save));
            },
            Back = () =>
            {
                _changingSave = false;
                ShowDialog(_databases);
            },
            GoToMainMenu = LeaveToMainMenu,
            UseViewButton = true
        };
    }

    private void BuildNewSaveDialog()
    {
        _newSave = new NewSaveDialog(_ui)
        {
            Create = (seed, difficulty) => ShowMainDialog(SaveStorage.Create(_database, _newName, seed, difficulty)),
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
                _newSave.Keep = true; // don't wipe what was typed
                ShowDialog(_newSave);
            }
        };
    }

    private void BuildMainDialog()
    {
        _main = new MainDialog(_ui,
            play: Play,
            changeSave: ChangeSave,
            changeDatabase: ChangeDatabase,
            delete: () =>
            {
                SaveStorage.Delete(_database, _save.Name);
                ShowDialog(_saves);
            });
    }

    // ------------------------------------------------------------ Change Database
    private string[] OtherDatabases() =>
        SaveStorage.ListDatabases()
            .Where(name => !string.Equals(name, _database, StringComparison.OrdinalIgnoreCase))
            .ToArray();

    private void ChangeDatabase()
    {
        if (OtherDatabases().Length == 0)
        {
            _main.Message = "Database: " + _database + "\nSave File: " + _save.Name + "\nNo other database yet.";
            return;
        }

        _changingDatabase = true;
        _databases.EmptyText = "No other database";
        ShowDialog(_databases);
    }

    // Backspace inside Change Database
    private void BackToMain()
    {
        _changingDatabase = false;
        _databases.EmptyText = "No database exist";
        _current.Hide();
        _current = _main;
        _main.Open("Database: " + _database + "\nSave File: " + _save.Name);
    }

    // ------------------------------------------------------------ Change Save File
    private string[] OtherSaves() =>
        SaveStorage.ListSaves(_database)
            .Where(name => !string.Equals(name, _save?.Name, StringComparison.OrdinalIgnoreCase))
            .ToArray();

    private void ChangeSave()
    {
        if (OtherSaves().Length == 0)
        {
            _main.Message = "Database: " + _database + "\nSave File: " + _save.Name + "\nNo other save file yet.";
            return;
        }

        _changingSave = true;
        ShowDialog(_saves);
    }

    // ------------------------------------------------------------ every frame
    public override void Update(GameTime gameTime)
    {
        if (_current == null) return;
        _ui.Update();
        _current.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    // Game1 draws Gum on top of this black screen
    public override void Draw(GameTime gameTime) => GraphicsDevice.Clear(Color.Black);

    public override void UnloadContent() => CloseMenu();
}