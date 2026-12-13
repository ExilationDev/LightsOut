using System;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// This file holds the small dialogs of the file menu:
//   NewSaveDialog  - seed and difficulty for a new save file
//   MainDialog     - Apply / Change Save File / Change Database / Delete Save File
//   ConfirmDialog  - "Delete this database?"  Yes / No
//   LoadingDialog  - a short loading bar

// ============================================================ NewSaveDialog
// Seed and difficulty for a new save file.
public class NewSaveDialog : Dialog
{
    public Action<int, Difficulty> Create; // called with the seed and the difficulty
    public Action Back, Advanced;          // Advanced = open the Options dialog
    public bool Keep;                      // true = keep what was typed (coming back from Options)

    private const int MaxSeedLength = 9;

    private readonly MenuButton _seedRow, _difficultyRow;
    private string _seed = "";
    private Difficulty _difficulty;

    public NewSaveDialog(MenuUI ui) : base(ui)
    {
        _seedRow = AddRow("", 14, () => Field = 0);
        _difficultyRow = AddRow("", 38, NextDifficulty);
        AddRow("Advanced Settings", 74, () => Advanced?.Invoke());
        AddBar("Back", 80, 109, 60, () => Back?.Invoke());
        AddBar("Create", 160, 109, 60, Confirm);
    }

    // A "row" button: a line of text with a ">" when selected.
    private MenuButton AddRow(string text, int y, Action onClick) =>
        Add(new MenuButton(Layer, new Rectangle(10, y, 130, 20), text, false, onClick));

    // Easy -> Normal -> Hard -> Easy ...
    private void NextDifficulty() =>
        _difficulty = (Difficulty)(((int)_difficulty + 1) % Enum.GetValues<Difficulty>().Length);

    public override void Open()
    {
        if (!Keep) { _seed = ""; _difficulty = Difficulty.Normal; }
        Keep = false;
        base.Open();
    }

    public override void Typed(char letter)
    {
        bool isBackspace = letter == '\b';
        bool isDigit = letter >= '0' && letter <= '9';

        if (isBackspace && _seed == "") Back?.Invoke(); // Backspace on an empty seed = go back
        else if (Field != 0) return;                    // only type while the seed row is selected
        else if (isBackspace) _seed = _seed[..^1];
        else if (isDigit && _seed.Length < MaxSeedLength) _seed += letter; // numbers only
    }

    protected override void Enter()
    {
        if (Field == 0) Confirm();
        else base.Enter();
    }

    protected override void Show()
    {
        string seedText = Field == 0 ? _seed + "_" : _seed != "" ? _seed : "random";
        _seedRow.Text = "Seed : " + seedText;
        _difficultyRow.Text = "Difficulty : " + _difficulty;
    }

    // No seed typed = pick a random one.
    private void Confirm()
    {
        int seed = _seed == "" ? Random.Shared.Next(1, 1000000000) : int.Parse(_seed);
        Create(seed, _difficulty);
    }
}

// ============================================================ MainDialog
// The menu you see after choosing a save file.
//   [ Apply ?         ] [ Change Save File ]
//   [ Change Database ] [ Delete Save File ]
// "Delete Save File" swaps the bottom row for a Yes / No question.
public class MainDialog : Dialog
{
    private const int Left = 10, Right = 160, Width = 130, Row1 = 74, Row2 = 100;
    private const int FirstQuestionButton = 4; // buttons 0-3 are the normal ones, 4-5 are "No" and "Yes"

    private string _info = ""; // "Database: ... / Save File: ..."

    public MainDialog(MenuUI ui, Action play, Action changeSave, Action changeDatabase, Action delete) : base(ui)
    {
        Columns = 2;

        // the normal buttons
        AddBar("Apply ?", Left, Row1, Width, play);
        AddBar("Change Save File", Right, Row1, Width, changeSave);
        AddBar("Change Database", Left, Row2, Width, changeDatabase);
        AddBar("Delete Save File", Right, Row2, Width, () => ShowQuestion(true));

        // the question buttons ("No" sits where "Delete" was, so a double click cannot delete by accident)
        AddBar("No, keep it", Right, Row2, Width, () => ShowQuestion(false));
        AddBar("Yes, delete it", Left, Row2, Width, delete);
    }

    public void Open(string info)
    {
        _info = info;
        Open();
        ShowQuestion(false);
    }

    // true = show the Yes / No question.  false = show the normal buttons.
    private void ShowQuestion(bool asking)
    {
        for (int i = 0; i < Buttons.Count; i++)
        {
            bool isQuestionButton = i >= FirstQuestionButton;
            Buttons[i].Visible = isQuestionButton == asking;
        }

        Field = asking ? FirstQuestionButton : 0; // start on "No"
        Message = asking ? "Delete this save file?\n" + _info : _info;
    }
}

// ============================================================ ConfirmDialog
// A Yes / No question (used before deleting a database). "No" is selected first.
public class ConfirmDialog : Dialog
{
    private const int NoButton = 1;

    public ConfirmDialog(MenuUI ui, Action yes, Action no) : base(ui)
    {
        Columns = 2;
        AddBar("Yes, delete it", 10, 100, 130, yes);
        AddBar("No, keep it", 160, 100, 130, no);
    }

    public override void Open()
    {
        base.Open();
        Field = NoButton;
    }
}

// ============================================================ LoadingDialog
// "Checking database..." with a bar. When the bar is full, the saved action runs.
public class LoadingDialog : Dialog
{
    private const float WaitSeconds = 0.7f, BarWidth = 268;

    private readonly TextRuntime _text;
    private readonly ColoredRectangleRuntime _fill; // the white part of the bar
    private string _label = "";
    private Action _then;   // what to do when the bar is full
    private float _time;

    public LoadingDialog(MenuUI ui) : base(ui)
    {
        _text = MenuUI.AddText(Layer, "", 16, 48);
        MenuUI.AddRect(Layer, 16, 80, (int)BarWidth, 8, MenuUI.Grey); // the empty bar
        _fill = MenuUI.AddRect(Layer, 16, 80, 0, 8, Color.White);
    }

    // Call this first, then Open(). "then" runs when the loading is done.
    public void Set(string label, Action then)
    {
        _label = label;
        _then = then;
        _time = 0;
    }

    protected override void Enter() { }     // there are no buttons here
    protected override void Move(int step) { }

    protected override void Show()
    {
        if (_then == null) return;

        _time += Seconds;
        int dots = 1 + (int)(_time * 5) % 3; // . .. ...
        _text.Text = _label + new string('.', dots);
        _fill.Width = BarWidth * Math.Min(_time / WaitSeconds, 1);
        if (_time < WaitSeconds) return;

        Action done = _then;
        _then = null; // make sure it only runs once
        done();
    }
}