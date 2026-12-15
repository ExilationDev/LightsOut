using System;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// the small dialogs: new save, loading bar, delete confirm

// asks for the seed and difficulty of a new save
public class NewSaveDialog : Dialog
{
    public Action<int, Difficulty> Create;
    public Action Back, Advanced;
    public bool Keep; // true = don't reset typed values (coming back from Options)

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

    private MenuButton AddRow(string text, int y, Action onClick) =>
        Add(new MenuButton(Layer, new Rectangle(10, y, 130, 20), text, false, onClick));

    // cycles Easy -> Normal -> Hard -> Easy
    private void NextDifficulty() =>
        _difficulty = (Difficulty)(((int)_difficulty + 1) % Enum.GetValues<Difficulty>().Length);

    public override void Open()
    {
        if (!Keep) { _seed = ""; _difficulty = Difficulty.Normal; }
        Keep = false;
        base.Open();
    }

    // digits only, backspace on empty seed goes back
    public override void Typed(char letter)
    {
        bool isBackspace = letter == '\b';
        bool isDigit = letter >= '0' && letter <= '9';

        if (isBackspace && _seed == "") Back?.Invoke();
        else if (Field != 0) return;
        else if (isBackspace) _seed = _seed[..^1];
        else if (isDigit && _seed.Length < MaxSeedLength) _seed += letter;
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

    // empty seed = random one
    private void Confirm()
    {
        int seed = _seed == "" ? Random.Shared.Next(1, 1000000000) : int.Parse(_seed);
        Create(seed, _difficulty);
    }
}

// loading bar, runs the action once it's full
public class LoadingDialog : Dialog
{
    private const float WaitSeconds = 0.7f, BarWidth = 268;

    private readonly TextRuntime _text;
    private readonly ColoredRectangleRuntime _fill;
    private string _label = "";
    private Action _then;
    private float _time;

    public LoadingDialog(MenuUI ui) : base(ui)
    {
        _text = MenuUI.AddText(Layer, "", 16, 48);
        MenuUI.AddRect(Layer, 16, 80, (int)BarWidth, 8, MenuUI.Grey);
        _fill = MenuUI.AddRect(Layer, 16, 80, 0, 8, Color.White);
    }

    // call this before Open()
    public void Set(string label, Action then)
    {
        _label = label;
        _then = then;
        _time = 0;
    }

    // no keys do anything while loading
    protected override void Enter() { }
    protected override void Move(int step) { }

    protected override void Show()
    {
        if (_then == null) return;

        _time += Seconds;
        int dots = 1 + (int)(_time * 5) % 3;
        _text.Text = _label + new string('.', dots);
        _fill.Width = BarWidth * Math.Min(_time / WaitSeconds, 1);
        if (_time < WaitSeconds) return;

        Action done = _then;
        _then = null; // so it only runs once
        done();
    }
}

// "Delete <name>?" with No / Yes. No is selected first so Enter doesn't delete by accident
public class ConfirmDialog : Dialog
{
    private readonly TextRuntime _text;
    private Action _yes, _no;

    public override Point PanelSize => new Point(250, 124);

    public ConfirmDialog(MenuUI ui) : base(ui)
    {
        Columns = 2; // left/right switches No and Yes
        _text = MenuUI.AddText(Layer, "", 16, 34);
        MenuUI.AddText(Layer, "This cannot be undone.", 16, 54);
        AddBar("No", 20, 96, 90, () => _no?.Invoke());
        AddBar("Yes, delete", 140, 96, 90, () => _yes?.Invoke());
    }

    // call this before Open()
    public void Set(string message, Action yes, Action no)
    {
        _text.Text = message;
        _yes = yes;
        _no = no;
    }

    // backspace = No
    public override void Typed(char letter)
    {
        if (letter == '\b') _no?.Invoke();
    }
}