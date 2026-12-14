using System;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;

namespace LightsOut.Scripts.Screens.File_menu;

// Used for databases and save files.
// Left = make a new one, right = pick an existing one (3 rows, scrolls).
public class PickerDialog : Dialog
{
    // set by MainMenuScreen
    public Func<string[]> Items;
    public Action<string> Create, Pick, DeleteItem;
    public Action Back;
    public Action GoToMainMenu;
    public bool UseViewButton;  // true = save picker
    public bool FromNewGame;    // true = no way back to the databases
    public string EmptyText = "No existing files yet";

    // button numbers in the Buttons list (keyboard order)
    private const int HeadingButton = 0;   // name box
    private const int FirstItem = 2;       // items are 2, 3, 4 (1 = Create)
    private const int LastItem = 4;
    private const int ViewButton = 5;
    private const int FirstDelete = 7;     // "x" buttons are 7, 8, 9 (6 = Back)
    private const int RowsShown = 3;
    private const int MaxNameLength = 12;

    private readonly TextRuntime _name, _title, _listArrow, _info;
    private readonly MenuButton[] _itemButtons = new MenuButton[RowsShown];
    private readonly MenuButton[] _deleteButtons = new MenuButton[RowsShown];
    private readonly MenuButton _viewButton, _backButton;
    private readonly float[] _xFade = new float[RowsShown]; // "x" visibility 0 to 1
    private readonly string _defaultName;
    private readonly bool _deletable;

    private string[] _items = Array.Empty<string>();
    private string _typed = "";
    private int _scroll;
    private bool _showList;

    public string Title { set => _title.Text = value; }

    public PickerDialog(MenuUI ui, string heading, string defaultName, bool deletable = false) : base(ui)
    {
        _defaultName = defaultName;
        _deletable = deletable;
        MessageY = 108;

        // ORDER matters: it is the keyboard order
        Add(new MenuButton(Layer, new Rectangle(10, 14, 130, 40), heading, false, () => Field = HeadingButton));
        AddBar("Create", 16, 62, 120, () => Create(_typed));
        AddItemButtons(deletable);
        _viewButton = AddBar("View Existing Files", 154, 33, 120, ShowTheList);
        _backButton = AddBar("Back", 16, 96, 120, OnBackPressed);
        AddDeleteButtons();

        _name = MenuUI.AddText(Layer, "", 16, 38);
        _title = MenuUI.AddText(Layer, "Existing :", 154, 14);
        _listArrow = MenuUI.AddText(Layer, ">", 145, 14);
        _info = MenuUI.AddText(Layer, "", 154, 96);
    }

    private void AddItemButtons(bool deletable)
    {
        int width = deletable ? 92 : 120; // room for the "x"
        for (int row = 0; row < RowsShown; row++)
        {
            int thisRow = row; // each button keeps its own row number
            _itemButtons[row] = AddBar("", 154, 33 + row * 20, width, () => Pick(_items[_scroll + thisRow]));
        }
    }

    private void AddDeleteButtons()
    {
        for (int row = 0; row < RowsShown; row++)
        {
            int thisRow = row;
            _deleteButtons[row] = AddBar("x", 250, 33 + row * 20, 24, () => DeleteItem?.Invoke(_items[_scroll + thisRow]));
        }
    }

    private void ShowTheList()
    {
        _showList = true;
        Field = FirstItem;
    }

    // From New Game it goes to the main menu, otherwise one step back
    private void OnBackPressed()
    {
        if (FromNewGame) GoToMainMenu?.Invoke();
        else Back?.Invoke();
    }

    // ------------------------------------------------------------ open
    public override void Open()
    {
        _items = Items();
        _typed = Message = "";
        _scroll = 0;
        _showList = !UseViewButton; // database picker shows its list right away
        base.Open();
        if (_items.Length > 0 && _showList) Field = FirstItem;
    }

    // ------------------------------------------------------------ typing
    public override void Typed(char letter)
    {
        if (letter == '\b' && _typed == "" && !FromNewGame) { Back?.Invoke(); return; } // Backspace on empty = back
        if (Field != HeadingButton) return; // only type in the name box

        if (letter == '\b') _typed = _typed[..Math.Max(0, _typed.Length - 1)];
        else if (_typed.Length < MaxNameLength && letter < 128 && (char.IsLetterOrDigit(letter) || letter == ' '))
            _typed += letter == ' ' ? '_' : letter; // space becomes underscore
    }

    protected override void Enter()
    {
        if (Field == HeadingButton) Create(_typed);
        else base.Enter();
    }

    // ------------------------------------------------------------ keyboard
    protected override void Move(int step)
    {
        bool onLastRow = Field == LastItem;
        bool onFirstRow = Field == FirstItem;

        // at the edge of the 3 rows, scroll instead of leaving
        if (_showList && step > 0 && onLastRow && _scroll + RowsShown < _items.Length) _scroll++;
        else if (_showList && step < 0 && onFirstRow && _scroll > 0) _scroll--;
        else
        {
            base.Move(step);
            while (Field >= FirstDelete) base.Move(step); // Up/Down skip the "x" buttons
        }
    }

    // Right = to the "x", Left = back to the item
    protected override bool Side(int direction)
    {
        int distanceToDelete = FirstDelete - FirstItem;
        bool onAnItem = Field >= FirstItem && Field <= LastItem;

        if (direction > 0 && onAnItem && Buttons[Field + distanceToDelete].Visible) Field += distanceToDelete;
        else if (direction < 0 && Field >= FirstDelete) Field -= distanceToDelete;
        else return false;
        return true;
    }

    // ------------------------------------------------------------ every frame
    protected override void Show()
    {
        bool hasItems = _items.Length > 0;

        ScrollWithMouseWheel();
        UpdateTexts(hasItems);
        UpdateMainButtons(hasItems);
        UpdateRows();
    }

    private void ScrollWithMouseWheel()
    {
        if (!_showList) return;
        int lastScroll = Math.Max(0, _items.Length - RowsShown);
        _scroll = Math.Clamp(_scroll + Ui.Wheel, 0, lastScroll);
    }

    private void UpdateTexts(bool hasItems)
    {
        _name.Text = Field == HeadingButton ? _typed + "_" : _typed != "" ? _typed : _defaultName;
        _listArrow.Visible = Active && (Field >= FirstItem && Field <= ViewButton || Field >= FirstDelete);

        bool showCount = _showList && !UseViewButton && _items.Length > RowsShown;
        _info.Y = hasItems ? 96 : 36;
        _info.Text = !hasItems ? EmptyText : showCount ? _items.Length + " files" : "";
    }

    private void UpdateMainButtons(bool hasItems)
    {
        _viewButton.Visible = UseViewButton && hasItems && !_showList;
        _backButton.Visible = UseViewButton;
        _backButton.Text = FromNewGame ? "Back To Main Menu" : "Back";
    }

    // The 3 rows and their "x" buttons
    private void UpdateRows()
    {
        for (int row = 0; row < RowsShown; row++)
        {
            bool rowIsUsed = _showList && _scroll + row < _items.Length;
            _itemButtons[row].Visible = rowIsUsed;
            _deleteButtons[row].Visible = rowIsUsed && _deletable;

            // "x" fades in on hover or keyboard selection
            bool rowIsSelected = Active && (Field == FirstItem + row || Field == FirstDelete + row);
            bool rowIsHovered = _itemButtons[row].Over || _deleteButtons[row].Over;
            bool showX = rowIsUsed && (rowIsHovered || rowIsSelected);

            _xFade[row] = MathHelper.Clamp(_xFade[row] + (showX ? 8 : -8) * Seconds, 0, 1);
            _deleteButtons[row].Opacity = _xFade[row];

            if (rowIsUsed) _itemButtons[row].Text = _items[_scroll + row];
        }
    }
}