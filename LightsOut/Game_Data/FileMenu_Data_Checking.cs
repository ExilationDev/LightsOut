using System;
using System.Globalization;
using LightsOut.Game_Data;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// save picker: new save on the left, existing saves on the right, details below
public class PickerDialog : Dialog
{
    public Func<string[]> Items;
    public Func<string, SaveInfo> Details;
    public Action<string> Create, Pick, Delete;
    public Action Back;
    public bool ShowBack = true;
    public string EmptyText = "No save files yet";

    public override Point PanelSize
    {
        get { return new Point(250, ShowBack ? 144 : 124); }
    }

    // button indexes: 0 = name box, 1 = Create, 2-4 = saves, 5-7 = X, 8 = Back
    private const int NameBox = 0, FirstSave = 2, FirstDelete = 5, Rows = 3;
    private const int MaxNameLength = 12;

    private readonly TextRuntime _name, _existing, _listArrow, _info, _detailTop, _detailBottom;
    private readonly MenuButton[] _saveButtons = new MenuButton[Rows];
    private readonly MenuButton[] _deleteButtons = new MenuButton[Rows];
    private readonly MenuButton _backButton;
    private readonly string _defaultName;

    private string[] _items = Array.Empty<string>();
    private string _typed = "";
    private string _detailsOf; // save whose details are shown
    private int _scroll;

    private bool OnSave
    {
        get { return Field >= FirstSave && Field < FirstSave + Rows; }
    }

    private bool OnDelete
    {
        get { return Field >= FirstDelete && Field < FirstDelete + Rows; }
    }

    public PickerDialog(MenuUI ui, string heading, string defaultName) : base(ui)
    {
        _defaultName = defaultName;
        MessageY = 84;

        // the order of adding = keyboard order
        Add(new MenuButton(Layer, new Rectangle(10, 10, 104, 40), heading, false, SelectNameBox));
        AddBar("Create", 14, 56, 96, CreateTyped);

        for (int i = 0; i < Rows; i++)
        {
            SaveRow row = new SaveRow(this, i);
            _saveButtons[i] = AddBar("", 124, 26 + i * 18, 96, row.Pick);
        }
        for (int i = 0; i < Rows; i++)
        {
            SaveRow row = new SaveRow(this, i);
            _deleteButtons[i] = AddBar("X", 224, 26 + i * 18, 16, row.Remove);
        }

        _backButton = AddBar("Back to Main Menu", 14, 122, 222, GoBack);

        _name = MenuUI.AddText(Layer, "", 16, 32);
        _existing = MenuUI.AddText(Layer, "Existing :", 124, 10);
        _listArrow = MenuUI.AddText(Layer, ">", 115, 10);
        _info = MenuUI.AddText(Layer, "", 124, 30);
        _detailTop = MenuUI.AddText(Layer, "", 16, 84);
        _detailBottom = MenuUI.AddText(Layer, "", 16, 102);
    }

    private void SelectNameBox()
    {
        Field = NameBox;
    }

    private void CreateTyped()
    {
        Create(_typed);
    }

    private void GoBack()
    {
        Back?.Invoke();
    }

    // one visible row of the save list
    private class SaveRow
    {
        private readonly PickerDialog _picker;
        private readonly int _row;

        public SaveRow(PickerDialog picker, int row)
        {
            _picker = picker;
            _row = row;
        }

        public void Pick()
        {
            _picker.Pick(_picker._items[_picker._scroll + _row]);
        }

        public void Remove()
        {
            _picker.Delete?.Invoke(_picker._items[_picker._scroll + _row]);
        }
    }

    public override void Open()
    {
        _items = Items();
        _typed = Message = "";
        _scroll = 0;
        _detailsOf = null;
        _detailTop.Text = _detailBottom.Text = "";
        base.Open();
        if (_items.Length > 0) Field = FirstSave;
    }

    // letters, numbers, space (becomes _)
    public override void Typed(char letter)
    {
        if (Field != NameBox) return;

        if (letter == '\b') _typed = _typed[..Math.Max(0, _typed.Length - 1)];
        else if (_typed.Length < MaxNameLength && letter < 128 && (char.IsLetterOrDigit(letter) || letter == ' '))
            _typed += letter == ' ' ? '_' : letter;
    }

    protected override void Enter()
    {
        if (Field == NameBox) Create(_typed);
        else base.Enter();
    }

    // up/down skip the X buttons and scroll at the list edges
    protected override void Move(int step)
    {
        if (OnDelete) Field -= Rows;

        if (step > 0 && Field == FirstSave + Rows - 1 && _scroll + Rows < _items.Length) _scroll++;
        else if (step < 0 && Field == FirstSave && _scroll > 0) _scroll--;
        else
        {
            do base.Move(step);
            while (OnDelete);
        }
    }

    // right = go to X, left = back to the save
    protected override bool Side(int direction)
    {
        if (direction > 0 && OnSave && Buttons[Field + Rows].Visible) Field += Rows;
        else if (direction < 0 && OnDelete) Field -= Rows;
        else return false;

        return true;
    }

    protected override void Show()
    {
        _scroll = Math.Clamp(_scroll + Ui.Wheel, 0, Math.Max(0, _items.Length - Rows));

        _name.Text = Field == NameBox ? _typed + "_" : _typed != "" ? _typed : _defaultName;
        _listArrow.Visible = Active && OnSave;
        _existing.Text = _items.Length > Rows ? "Existing : " + _items.Length + " files" : "Existing :";
        _info.Text = _items.Length > 0 ? "" : EmptyText;
        _backButton.Visible = ShowBack;

        for (int row = 0; row < Rows; row++)
        {
            bool used = _scroll + row < _items.Length;
            _saveButtons[row].Visible = _deleteButtons[row].Visible = used;
            if (used) _saveButtons[row].Text = _items[_scroll + row];
        }

        ShowDetails();
    }

    // reads the file only when the selected save changes
    private void ShowDetails()
    {
        int row = OnSave ? Field - FirstSave : OnDelete ? Field - FirstDelete : -1;
        string save = row >= 0 && _scroll + row < _items.Length ? _items[_scroll + row] : null;
        if (save == _detailsOf) return;

        _detailsOf = save;
        SaveInfo info = save != null ? Details?.Invoke(save) : null;

        _detailTop.Text = info == null ? "" : info.Difficulty + " - Seed : " + info.Seed;
        _detailBottom.Text = info == null ? "" : "Saved : " + info.Saved.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }
}
