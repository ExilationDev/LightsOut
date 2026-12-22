using System;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// seed and difficulty of a new save
public class NewSaveDialog : Dialog
{
    public Action<int, Difficulty> Create;
    public Action Back;

    private const int MaxSeedLength = 9;

    private readonly MenuButton _seedRow, _difficultyRow;
    private string _seed = "";
    private Difficulty _difficulty;

    public override Point PanelSize
    {
        get { return new Point(MenuUI.DefaultWidth, 100); }
    }

    public NewSaveDialog(MenuUI ui) : base(ui)
    {
        _seedRow = AddRow("", 14, SelectSeed);
        _difficultyRow = AddRow("", 38, NextDifficulty);
        AddBar("Back", 80, 72, 60, GoBack);
        AddBar("Create", 160, 72, 60, Confirm);
    }

    private MenuButton AddRow(string text, int y, Action onClick)
    {
        Rectangle area = new Rectangle(10, y, 130, 20);
        return Add(new MenuButton(Layer, area, text, false, onClick));
    }

    private void SelectSeed()
    {
        Field = 0;
    }

    private void GoBack()
    {
        if (Back != null) Back();
    }

    private void NextDifficulty()
    {
        int count = Enum.GetValues<Difficulty>().Length;
        _difficulty = (Difficulty)(((int)_difficulty + 1) % count);
    }

    public override void Open()
    {
        _seed = "";
        _difficulty = Difficulty.Normal;
        base.Open();
    }

    // digits only; backspace on an empty seed goes back
    public override void Typed(char letter)
    {
        if (letter == Backspace)
        {
            if (_seed == "") GoBack();
            else if (Field == 0) _seed = _seed.Substring(0, _seed.Length - 1);
        }
        else if (Field == 0 && char.IsAsciiDigit(letter) && _seed.Length < MaxSeedLength)
        {
            _seed += letter;
        }
    }

    // holding only erases, it never goes back
    protected override void BackspaceHeld()
    {
        if (_seed != "") Typed(Backspace);
    }

    protected override void Enter()
    {
        if (Field == 0) Confirm();
        else base.Enter();
    }

    protected override void Show()
    {
        if (Field == 0) _seedRow.Text = "Seed : " + _seed + "_";
        else if (_seed != "") _seedRow.Text = "Seed : " + _seed;
        else _seedRow.Text = "Seed : random";

        _difficultyRow.Text = "Difficulty : " + _difficulty;
    }

    private void Confirm()
    {
        int seed;
        if (_seed == "") seed = Random.Shared.Next(1, 1000000000);
        else seed = int.Parse(_seed);

        Create(seed, _difficulty);
    }
}

// loading bar, runs the action once when full
// the bar is a ColoredRectangleRuntime whose Width grows every frame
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

    // call before Open()
    public void Set(string label, Action then)
    {
        _label = label;
        _then = then;
        _time = 0;
    }

    // ignore keys while loading
    protected override void Enter() { }
    protected override void Move(int step) { }

    protected override void Show()
    {
        if (_then == null) return;

        _time += Seconds;
        _text.Text = _label + new string('.', 1 + (int)(_time * 5) % 3);
        _fill.Width = BarWidth * Math.Min(_time / WaitSeconds, 1);
        if (_time < WaitSeconds) return;

        Action done = _then;
        _then = null;
        done();
    }
}

// "are you sure?" popup. "No" is first so Enter never confirms by accident
// used for: delete, rename, new game, quit
public class ConfirmDialog : Dialog
{
    private readonly TextRuntime _text, _detail;
    private readonly MenuButton _yesButton;
    private Action _yes, _no;

    public override Point PanelSize
    {
        get { return new Point(250, 124); }
    }

    public ConfirmDialog(MenuUI ui) : base(ui)
    {
        Columns = 2;
        _text = MenuUI.AddText(Layer, "", 16, 34);
        _detail = MenuUI.AddText(Layer, "", 16, 54);
        AddBar("No", 20, 96, 90, SayNo);
        _yesButton = AddBar("Yes", 140, 96, 90, SayYes);
    }

    // call before Open()
    public void Set(string message, string detail, string yesLabel, Action yes, Action no)
    {
        _text.Text = message;
        _detail.Text = detail;
        _yesButton.Text = yesLabel;
        _yes = yes;
        _no = no;
    }

    private void SayYes()
    {
        if (_yes != null) _yes();
    }

    private void SayNo()
    {
        if (_no != null) _no();
    }

    public override void Typed(char letter)
    {
        if (letter == '\b') SayNo();
    }
}

// a message with one Back button (for example "No save data found")
public class MessageDialog : Dialog
{
    public Action Back;

    private readonly TextRuntime _text;

    public override Point PanelSize
    {
        get { return new Point(250, 104); }
    }

    public MessageDialog(MenuUI ui) : base(ui)
    {
        _text = MenuUI.AddText(Layer, "", 16, 34);
        AddBar("Back", 20, 74, 210, GoBack);
    }

    // call before Open()
    public void Set(string title, string text)
    {
        Message = title;
        _text.Text = text;
    }

    private void GoBack()
    {
        if (Back != null) Back();
    }

    public override void Typed(char letter)
    {
        if (letter == '\b') GoBack();
    }
}

// rename a save: edit the name and press Rename (the confirm dialog then asks "are you sure?")
// the same name is invalid (nothing to change), a taken name becomes Name(2) later in SaveStorage
public class RenameDialog : Dialog
{
    public Action<string> Rename; // gets the new name
    public Action Back;

    private const int NameRow = 0;

    private readonly MenuButton _nameRow;
    private readonly TextRuntime _oldText, _invalid;
    private string _oldName = "";
    private string _typed = "";

    public override Point PanelSize
    {
        get { return new Point(250, 124); }
    }

    public RenameDialog(MenuUI ui) : base(ui)
    {
        Message = "Rename save file";
        _oldText = MenuUI.AddText(Layer, "", 16, 28);
        _nameRow = Add(new MenuButton(Layer, new Rectangle(10, 48, 230, 20), "", false, SelectName));
        _invalid = MenuUI.AddText(Layer, "", 16, 72);
        _invalid.Color = new Color(230, 90, 90);
        AddBar("Back", 20, 100, 90, GoBack);
        AddBar("Rename", 140, 100, 90, Confirm);
    }

    // call before Open(): the box starts with the old name so you can edit it
    public void Set(string oldName)
    {
        _oldName = oldName;
        _typed = oldName;
        _invalid.Text = "";
    }

    private void SelectName()
    {
        Field = NameRow;
    }

    private void GoBack()
    {
        if (Back != null) Back();
    }

    public override void Typed(char letter)
    {
        if (Field != NameRow) return;

        _typed = SaveStorage.TypeInto(_typed, letter);
        _invalid.Text = "";
    }

    protected override void BackspaceHeld()
    {
        Typed(Backspace);
    }

    protected override void Enter()
    {
        if (Field == NameRow) Confirm();
        else base.Enter();
    }

    protected override void Show()
    {
        _oldText.Text = "Old : " + _oldName;
        _nameRow.Text = "New : " + _typed;
        if (Field == NameRow) _nameRow.Text = "New : " + _typed + "_";
    }

    private void Confirm()
    {
        string name = _typed.Trim();

        if (name == "") _invalid.Text = "Invalid : type a name";
        else if (string.Equals(name, _oldName, StringComparison.OrdinalIgnoreCase)) _invalid.Text = "Invalid : the name is the same";
        else if (Rename != null) Rename(name);
    }
}