using System;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// the save picker popup
// left = new save (name box + Create), right = existing saves (3 rows, scrolls, X to delete)
public class PickerDialog : Dialog
{
    // filled in by FileMenu_Screen
    public Func<string[]> Items;
    public Action<string> Create, Pick, Delete;
    public Action Back;
    public string EmptyText = "No save files yet";

    public override Point PanelSize => new Point(250, 124);

    // indexes in the Buttons list (keyboard order)
    private const int HeadingButton = 0;   // name box (1 = Create)
    private const int FirstItem = 2;       // save rows are 2, 3, 4
    private const int LastItem = 4;
    private const int FirstDelete = 5;     // X buttons are 5, 6, 7
    private const int LastDelete = 7;      // 8 = Back to Main Menu
    private const int RowsShown = 3;
    private const int MaxNameLength = 12;

    private readonly TextRuntime _name, _listArrow, _info;
    private readonly MenuButton[] _itemButtons = new MenuButton[RowsShown];
    private readonly MenuButton[] _deleteButtons = new MenuButton[RowsShown];
    private readonly string _defaultName;

    private string[] _items = Array.Empty<string>();
    private string _typed = "";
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
        AddBar("Back to Main Menu", 14, 100, 222, () => Back?.Invoke());

        _name = MenuUI.AddText(Layer, "", 16, 32);
        MenuUI.AddText(Layer, "Existing :", 124, 10);
        _listArrow = MenuUI.AddText(Layer, ">", 115, 10);
        _info = MenuUI.AddText(Layer, "", 124, 80);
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

        _info.Y = hasItems ? 80 : 30;
        _info.Text = !hasItems ? EmptyText : _items.Length > RowsShown ? _items.Length + " files" : "";

        for (int row = 0; row < RowsShown; row++)
        {
            bool rowIsUsed = _scroll + row < _items.Length;
            _itemButtons[row].Visible = rowIsUsed;
            _deleteButtons[row].Visible = rowIsUsed;
            if (rowIsUsed) _itemButtons[row].Text = _items[_scroll + row];
        }
    }
}