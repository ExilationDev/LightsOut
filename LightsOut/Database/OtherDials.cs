using System;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens.File_menu;

/// <summary>Seed and difficulty for a new save file.</summary>
public class NewSaveDialog : Dialog
{
    private const int SeedRow = 0;
    private const int MaxSeedDigits = 9; // keeps the number inside an int

    private static readonly int DifficultyCount = Enum.GetValues(typeof(Difficulty)).Length;

    public Action<int, Difficulty> Create;
    public Action Back, Advanced; // Advanced = open the Options dialog
    public bool Keep;             // true = do not reset what was typed (used when returning from Options)

    private string _seed = "";
    private Difficulty _difficulty = Difficulty.Normal;

    public NewSaveDialog(MenuUI ui) : base(ui)
    {
        // Buttons: 0 seed row | 1 difficulty row | 2 Advanced | 3 Back | 4 Create
        AddRow("", 14, () => Selected = SeedRow);
        AddRow("", 38, () => _difficulty = (Difficulty)(((int)_difficulty + 1) % DifficultyCount));
        AddRow("Advanced Settings", 74, () => Advanced?.Invoke());
        AddBar("Back", 80, 109, 60, () => Back?.Invoke());
        AddBar("Create", 160, 109, 60, CreateSave);
    }

    private void AddRow(string text, int y, Action onClick) =>
        Add(new MenuButton(Layer, new Rectangle(10, y, 130, 20), text, false, onClick));

    public override void Open()
    {
        if (!Keep)
        {
            _seed = "";
            _difficulty = Difficulty.Normal;
        }
        Keep = false;
        base.Open();
    }

    public override void Typed(char c)
    {
        if (c == '\b')
        {
            if (_seed.Length == 0) Back?.Invoke();                 // Backspace on an empty seed = go back
            else if (Selected == SeedRow) _seed = _seed[..^1];
            return;
        }

        if (Selected == SeedRow && c >= '0' && c <= '9' && _seed.Length < MaxSeedDigits) _seed += c;
    }

    protected override void PressSelected()
    {
        if (Selected == SeedRow) CreateSave();
        else base.PressSelected();
    }

    protected override void UpdateContent()
    {
        Buttons[0].Text = "Seed : " + (Selected == SeedRow ? _seed + "_" : _seed.Length > 0 ? _seed : "random");
        Buttons[1].Text = "Difficulty : " + _difficulty;
    }

    private void CreateSave()
    {
        int seed = _seed.Length == 0 ? Random.Shared.Next(1, 1_000_000_000) : int.Parse(_seed); // no seed = random
        Create?.Invoke(seed, _difficulty);
    }
}

/// <summary>
/// The page shown after a database and save file are chosen.
///   [ Apply           ] [ Change Save File ]
///   [ Change Database ] [ Delete Save File ]
/// "Delete" swaps in a yes / no question at the same spot, so a double-click cannot delete by accident.
/// </summary>
public class MainDialog : Dialog
{
    // Button order: 0-3 normal buttons | 4-5 the delete question
    private const int ApplyButton = 0;
    private const int KeepButton = 4;

    private const int Left = 10, Right = 160, Width = 130, Row1 = 74, Row2 = 100;

    private string _info = "";

    public MainDialog(MenuUI ui, Action apply, Action changeSave, Action changeDatabase, Action delete) : base(ui)
    {
        Columns = 2;
        AddBar("Apply", Left, Row1, Width, apply);
        AddBar("Change Save File", Right, Row1, Width, changeSave);
        AddBar("Change Database", Left, Row2, Width, changeDatabase);
        AddBar("Delete Save File", Right, Row2, Width, () => AskToDelete(true));
        AddBar("No, keep it", Right, Row2, Width, () => AskToDelete(false)); // same spot as "Delete"
        AddBar("Yes, delete it", Left, Row2, Width, delete);
    }

    /// <summary>Shows the dialog with a short description of the chosen database and save.</summary>
    public void Open(string info)
    {
        _info = info;
        Open();
        AskToDelete(false);
    }

    private void AskToDelete(bool asking)
    {
        for (int i = 0; i < Buttons.Count; i++) Buttons[i].Visible = (i >= KeepButton) == asking;

        Selected = asking ? KeepButton : ApplyButton; // the safe answer is selected first
        Message = asking ? "Delete this save file?\n" + _info : _info;
    }
}

/// <summary>Yes / no question before deleting a database. "No" is selected first.</summary>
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
        Selected = NoButton;
    }
}

/// <summary>"Checking database..." with a progress bar. After a short wait it runs an action.</summary>
public class LoadingDialog : Dialog
{
    private const float Duration = 0.7f;
    private const float BarWidth = 268f;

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

    /// <summary>Call before Open(). <paramref name="then"/> runs when the wait is over.</summary>
    public void Start(string label, Action then)
    {
        _label = label;
        _then = then;
        _time = 0f;
    }

    // This dialog has no buttons.
    protected override void PressSelected() { }
    protected override void Move(int step) { }

    protected override void UpdateContent()
    {
        if (_then == null) return;

        _time += DeltaTime;
        _text.Text = _label + new string('.', 1 + (int)(_time * 5) % 3); // ".", "..", "..."
        _fill.Width = BarWidth * Math.Min(_time / Duration, 1f);
        if (_time < Duration) return;

        Action done = _then;
        _then = null;
        done();
    }
}