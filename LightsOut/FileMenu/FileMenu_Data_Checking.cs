using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// save picker: new save on the left, existing saves on the right (E = rename, X = delete), details below
public class PickerDialog : Dialog
{
    public Func<string[]> Items;
    public Func<string, SaveInfo> Details;
    public Action<string> Create, Pick, Edit, Delete;
    public Action Back;
    public bool ShowBack = true;
    public string EmptyText = "No save files yet";

    public override Point PanelSize
    {
        get { return new Point(270, ShowBack ? 144 : 124); }
    }

    // button indexes: 0 = name box, 1 = Create, 2-4 = saves, 5-7 = E (rename), 8-10 = X (delete), 11 = Back
    private const int NameBox = 0, FirstSave = 2, FirstEdit = 5, FirstDelete = 8, Rows = 3;

    private readonly TextRuntime _name, _existing, _listArrow, _info, _detailTop, _detailBottom;
    private readonly MenuButton[] _saveButtons = new MenuButton[Rows];
    private readonly MenuButton[] _editButtons = new MenuButton[Rows];
    private readonly MenuButton[] _deleteButtons = new MenuButton[Rows];
    private readonly MenuButton _backButton;
    private readonly string _defaultName;

    private string[] _items = Array.Empty<string>();
    private string _typed = "";
    private string _detailsOf; // save whose details are shown
    private int _scroll;

    // the list has 3 columns: the save, its E button and its X button
    private bool OnList
    {
        get { return Field >= FirstSave && Field < FirstDelete + Rows; }
    }

    private bool OnSave
    {
        get { return OnList && Field < FirstEdit; }
    }

    private bool OnSideButton // E or X
    {
        get { return OnList && !OnSave; }
    }

    private int Row // which row of the list the selected button is on
    {
        get { return (Field - FirstSave) % Rows; }
    }

    public PickerDialog(MenuUI ui, string heading, string defaultName) : base(ui)
    {
        _defaultName = defaultName;
        MessageY = 84;

        // the order of adding = keyboard order
        Add(new MenuButton(Layer, new Rectangle(10, 10, 104, 40), heading, false, SelectNameBox));
        AddBar("Create", 14, 56, 96, CreateTyped);

        SaveRow[] rows = new SaveRow[Rows];
        for (int i = 0; i < Rows; i++) rows[i] = new SaveRow(this, i);

        // saves first, then the E buttons, then the X buttons (keyboard order)
        for (int i = 0; i < Rows; i++) _saveButtons[i] = AddBar("", 124, 26 + i * 18, 96, rows[i].Pick);
        for (int i = 0; i < Rows; i++) _editButtons[i] = AddBar("E", 224, 26 + i * 18, 16, rows[i].Rename);
        for (int i = 0; i < Rows; i++) _deleteButtons[i] = AddBar("X", 244, 26 + i * 18, 16, rows[i].Remove);

        _backButton = AddBar("Back to Main Menu", 14, 122, 242, GoBack);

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
        if (Back != null) Back();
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

        // the save name shown on this row
        private string Name()
        {
            return _picker._items[_picker._scroll + _row];
        }

        public void Pick()
        {
            _picker.Pick(Name());
        }

        public void Rename()
        {
            if (_picker.Edit != null) _picker.Edit(Name());
        }

        public void Remove()
        {
            if (_picker.Delete != null) _picker.Delete(Name());
        }
    }

    public override void Open()
    {
        _items = Items();
        _typed = "";
        Message = "";
        _scroll = 0;
        _detailsOf = null;
        _detailTop.Text = "";
        _detailBottom.Text = "";
        base.Open();
        if (_items.Length > 0) Field = FirstSave;
    }

    // letters, numbers, space (becomes _)
    public override void Typed(char letter)
    {
        if (Field == NameBox) _typed = SaveStorage.TypeInto(_typed, letter);
    }

    protected override void BackspaceHeld()
    {
        Typed(Backspace);
    }

    protected override void Enter()
    {
        if (Field == NameBox) Create(_typed);
        else base.Enter();
    }

    // up/down skip the E and X buttons and scroll at the list edges
    protected override void Move(int step)
    {
        if (OnSideButton) Field = FirstSave + Row;

        if (step > 0 && Field == FirstSave + Rows - 1 && _scroll + Rows < _items.Length) _scroll++;
        else if (step < 0 && Field == FirstSave && _scroll > 0) _scroll--;
        else
        {
            do base.Move(step);
            while (OnSideButton);
        }
    }

    // right = save -> E -> X, left = the other way
    protected override bool Side(int direction)
    {
        if (direction > 0 && OnList && Field < FirstDelete && Buttons[Field + Rows].Visible) Field += Rows;
        else if (direction < 0 && OnSideButton) Field -= Rows;
        else return false;

        return true;
    }

    protected override void Show()
    {
        _scroll = Math.Clamp(_scroll + Ui.Wheel, 0, Math.Max(0, _items.Length - Rows));

        ShowNameBox();
        _listArrow.Visible = Active && OnSave;
        _existing.Text = _items.Length > Rows ? "Existing : " + _items.Length + " files" : "Existing :";
        _info.Text = "";
        if (_items.Length == 0) _info.Text = EmptyText;
        _backButton.Visible = ShowBack;

        for (int row = 0; row < Rows; row++)
        {
            bool used = _scroll + row < _items.Length;
            _saveButtons[row].Visible = used;
            _editButtons[row].Visible = used;
            _deleteButtons[row].Visible = used;
            if (used) _saveButtons[row].Text = _items[_scroll + row];
        }

        ShowDetails();
    }

    // typing: show a cursor. Not typing and empty: show the default name
    private void ShowNameBox()
    {
        if (Field == NameBox) _name.Text = _typed + "_";
        else if (_typed != "") _name.Text = _typed;
        else _name.Text = _defaultName;
    }

    // does this save file have a save state?
    private static string StateText(SaveInfo info)
    {
        if (info.Died) return "You died";
        return info.Level == null ? "No state" : "Level " + info.Level;
    }

    // reads the file only when the selected save changes
    private void ShowDetails()
    {
        string save = null; // the save on the selected row, if any
        if (OnList && _scroll + Row < _items.Length) save = _items[_scroll + Row];

        if (save == _detailsOf) return;

        _detailsOf = save;
        SaveInfo info = null;
        if (save != null && Details != null) info = Details(save);

        if (info == null)
        {
            _detailTop.Text = "";
            _detailBottom.Text = "";
            return;
        }

        string savedTime = info.Saved.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        _detailTop.Text = info.Difficulty + " - Seed : " + info.Seed;
        _detailBottom.Text = StateText(info) + " - Saved : " + savedTime;
    }
}