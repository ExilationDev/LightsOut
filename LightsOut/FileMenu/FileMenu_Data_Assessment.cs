using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// the save picker popup
// left = new save (name box + Create), right = existing saves (3 rows, scrolls, X to delete)
// under them = details of the save that is selected (difficulty, seed, when it was saved)
// "Back to Main Menu" only shows if ShowBack is true (not at game start)
public class PickerDialog : Dialog
{
    // filled in by FileMenu_Screen
    public Func<string[]> Items;
    public Func<string, SaveInfo> Details;
    public Action<string> Create, Pick, Delete;
    public Action Back;
    public bool ShowBack = true;   // false = first file menu, nothing to go back to
    public string EmptyText = "No save files yet";

    // taller when the Back button is there
    public override Point PanelSize => new Point(250, ShowBack ? 144 : 124);

    // indexes in the Buttons list (keyboard order)
    private const int HeadingButton = 0;   // name box (1 = Create)
    private const int FirstItem = 2;       // save rows are 2, 3, 4
    private const int LastItem = 4;
    private const int FirstDelete = 5;     // X buttons are 5, 6, 7
    private const int LastDelete = 7;      // 8 = Back to Main Menu (hidden if ShowBack is false)
    private const int RowsShown = 3;
    private const int MaxNameLength = 12;

    private readonly TextRuntime _name, _existing, _listArrow, _info, _detailTop, _detailBottom;
    private readonly MenuButton[] _itemButtons = new MenuButton[RowsShown];
    private readonly MenuButton[] _deleteButtons = new MenuButton[RowsShown];
    private readonly MenuButton _backButton;
    private readonly string _defaultName;

    private string[] _items = Array.Empty<string>();
    private string _typed = "";
    private string _detailsOf;   // save the details texts are showing now (so we don't read the file every frame)
    private int _scroll;

    public PickerDialog(MenuUI ui, string heading, string defaultName) : base(ui)
    {
        _defaultName = defaultName;
        MessageY = 84;

        // order matters, it's the keyboard order
        Add(new MenuButton(Layer, new Rectangle(10, 10, 104, 40), heading, false, () => Field = HeadingButton));
        AddBar("Create", 14, 56, 96, () => Create(_typed));
        AddItemButtons();
        AddDeleteButtons();
        _backButton = AddBar("Back to Main Menu", 14, 122, 222, () => Back?.Invoke());

        _name = MenuUI.AddText(Layer, "", 16, 32);
        _existing = MenuUI.AddText(Layer, "Existing :", 124, 10);
        _listArrow = MenuUI.AddText(Layer, ">", 115, 10);
        _info = MenuUI.AddText(Layer, "", 124, 30);          // only used when there are no saves
        _detailTop = MenuUI.AddText(Layer, "", 16, 84);      // details of the selected save
        _detailBottom = MenuUI.AddText(Layer, "", 16, 102);
    }

    private void AddItemButtons()
    {
        for (int row = 0; row < RowsShown; row++)
        {
            int thisRow = row; // copy so each button keeps its own row
            _itemButtons[row] = AddBar("", 124, 26 + row * 18, 96, () => Pick(_items[_scroll + thisRow]));
        }
    }

    // the X next to each save, deletes that one
    private void AddDeleteButtons()
    {
        for (int row = 0; row < RowsShown; row++)
        {
            int thisRow = row;
            _deleteButtons[row] = AddBar("X", 224, 26 + row * 18, 16, () => Delete?.Invoke(_items[_scroll + thisRow]));
        }
    }

    // reload the list every time it opens
    public override void Open()
    {
        _items = Items();
        _typed = Message = "";
        _scroll = 0;
        _detailsOf = null;
        _detailTop.Text = _detailBottom.Text = "";
        base.Open();
        if (_items.Length > 0) Field = FirstItem;
    }

    // letters, numbers and space only, space turns into underscore
    public override void Typed(char letter)
    {
        if (Field != HeadingButton) return;

        if (letter == '\b') _typed = _typed[..Math.Max(0, _typed.Length - 1)];
        else if (_typed.Length < MaxNameLength && letter < 128 && (char.IsLetterOrDigit(letter) || letter == ' '))
            _typed += letter == ' ' ? '_' : letter;
    }

    protected override void Enter()
    {
        if (Field == HeadingButton) Create(_typed);
        else base.Enter();
    }

    private static bool IsDelete(int button) => button >= FirstDelete && button <= LastDelete;

    // up/down/tab skip the X buttons and scroll at the list edges
    protected override void Move(int step)
    {
        if (IsDelete(Field)) Field -= FirstDelete - FirstItem;

        bool onLastRow = Field == LastItem;
        bool onFirstRow = Field == FirstItem;

        if (step > 0 && onLastRow && _scroll + RowsShown < _items.Length) _scroll++;
        else if (step < 0 && onFirstRow && _scroll > 0) _scroll--;
        else
        {
            do base.Move(step);
            while (IsDelete(Field));
        }
    }

    // right on a save = its X, left on an X = back to the save
    protected override bool Side(int direction)
    {
        bool onItem = Field >= FirstItem && Field <= LastItem;

        if (onItem && direction > 0 && Buttons[Field + (FirstDelete - FirstItem)].Visible)
        {
            Field += FirstDelete - FirstItem;
            return true;
        }

        if (IsDelete(Field) && direction < 0)
        {
            Field -= FirstDelete - FirstItem;
            return true;
        }

        return false;
    }

    // updates the texts, scroll and which rows are visible
    protected override void Show()
    {
        bool hasItems = _items.Length > 0;

        int lastScroll = Math.Max(0, _items.Length - RowsShown);
        _scroll = Math.Clamp(_scroll + Ui.Wheel, 0, lastScroll);

        _name.Text = Field == HeadingButton ? _typed + "_" : _typed != "" ? _typed : _defaultName;
        _listArrow.Visible = Active && Field >= FirstItem && Field <= LastItem;

        _existing.Text = _items.Length > RowsShown ? "Existing : " + _items.Length + " files" : "Existing :";
        _info.Text = hasItems ? "" : EmptyText;

        _backButton.Visible = ShowBack;

        for (int row = 0; row < RowsShown; row++)
        {
            bool rowIsUsed = _scroll + row < _items.Length;
            _itemButtons[row].Visible = rowIsUsed;
            _deleteButtons[row].Visible = rowIsUsed;
            if (rowIsUsed) _itemButtons[row].Text = _items[_scroll + row];
        }

        ShowDetails();
    }

    // which of the 3 rows the selection is on (the save or its X), -1 if it's on something else
    private int SelectedRow()
    {
        if (Field >= FirstItem && Field <= LastItem) return Field - FirstItem;
        if (IsDelete(Field)) return Field - FirstDelete;
        return -1;
    }

    // difficulty, seed and date of the selected save, blank if no save is selected
    // only reads the file again when the selected save changes
    private void ShowDetails()
    {
        int row = SelectedRow();
        string save = row >= 0 && _scroll + row < _items.Length ? _items[_scroll + row] : null;
        if (save == _detailsOf) return;

        _detailsOf = save;
        SaveInfo info = save != null && Details != null ? Details(save) : null;

        _detailTop.Text = info == null ? "" : info.Difficulty + " - Seed : " + info.Seed;
        _detailBottom.Text = info == null ? "" : "Saved : " + info.Saved.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }
}