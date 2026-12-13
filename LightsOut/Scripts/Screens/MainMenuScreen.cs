using System;
using System.Linq;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

// The file menu. The path through it:
//   database  ->  save file (or a new one)  ->  main dialog  ->  Apply starts the game
//
// This class is split into two files:
//   MainMenuScreen.cs   (this one)   the fields, building the dialogs, and the "Change ..." buttons
//   Database_Steps.cs                what happens after each choice (open, choose, play, close)
public sealed partial class MainMenuScreen : GameScreen
{
    // ---- Game1 sets these two ----
    public Action OnNewGame;        // runs when the player presses Apply (go on to the next stage)
    public Action OnBackToMainMenu; // runs when the player presses "Back To Main Menu"

    // ---- the dialogs (one screen each) ----
    private MenuUI _ui;
    private PickerDialog _databases, _saves; // pick or make a database / a save file
    private NewSaveDialog _newSave;          // seed and difficulty
    private OptionsDialog _options;          // volume
    private LoadingDialog _loading;          // "Checking database..."
    private ConfirmDialog _confirmDb;        // "Delete this database?"
    private MainDialog _main;                // Apply / Change Save File / ...

    // ---- what is going on right now ----
    private Dialog _current;      // the dialog that is on the screen
    private Dialog _confirmBack;  // where to go when the answer is "No"
    private string _database;     // the chosen database
    private string _newName;      // the name typed for a new save file
    private string _dbToDelete;   // the database we are asking about
    private SaveData _save;       // the chosen save file
    private bool _changingDatabase; // true = "Change Database": the list hides the database in use
    private bool _changingSave;     // true = "Change Save File": the list hides the save in use

    public MainMenuScreen(Game game) : base(game) { }

    // ------------------------------------------------------------ build everything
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

    // Pick a database (each one has an "x" to delete it).
    private void BuildDatabasePicker()
    {
        _databases = new PickerDialog(_ui, "New Database :", "Data", deletable: true)
        {
            EmptyText = "No database exist",
            DeleteItem = name => AskDeleteDatabase(name, _databases),
            Items = () => _changingDatabase ? OtherDatabases() : SaveStorage.ListDatabases(),
            Back = () => { if (_changingDatabase) BackToMain(); }, // Backspace on an empty name
            Create = name => ChooseDatabase(SaveStorage.CreateDatabase(name)),
            Pick = name =>
            {
                string database = SaveStorage.IsValidDatabase(name) ? name : null;
                ShowLoading("Checking database", () => ChooseDatabase(database));
            }
        };
    }

    // Pick a save file.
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
                _newSave.Keep = true; // do not wipe what was typed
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

    // ------------------------------------------------------------ "Change Database"
    // All databases except the one in use.
    private string[] OtherDatabases() =>
        SaveStorage.ListDatabases()
            .Where(name => !string.Equals(name, _database, StringComparison.OrdinalIgnoreCase))
            .ToArray();

    // Opens the database list, but only if there is another database to choose.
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

    // Back to the main dialog (Backspace inside "Change Database").
    private void BackToMain()
    {
        _changingDatabase = false;
        _databases.EmptyText = "No database exist";
        _current.Hide();
        _current = _main;
        _main.Open("Database: " + _database + "\nSave File: " + _save.Name);
    }

    // ------------------------------------------------------------ "Change Save File"
    // All saves of this database except the one in use.
    private string[] OtherSaves() =>
        SaveStorage.ListSaves(_database)
            .Where(name => !string.Equals(name, _save?.Name, StringComparison.OrdinalIgnoreCase))
            .ToArray();

    // Opens the save list, but only if there is another save to choose.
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

    // Game1 draws the Gum menu on top of this black screen.
    public override void Draw(GameTime gameTime) => GraphicsDevice.Clear(Color.Black);

    public override void UnloadContent() => CloseMenu();
}