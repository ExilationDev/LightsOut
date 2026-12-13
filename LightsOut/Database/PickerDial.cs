using System;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens.File_menu;

/// <summary>
/// Left side: type a name and press Create. Right side: pick one that already exists.
/// Used for both databases (with a small "x" to delete) and save files.
/// </summary>
public class PickerDialog : Dialog
{
    // Button order inside Buttons:
    // 0 name box | 1 Create | 2-4 list rows | 5 "View Existing Files" | 6 Back | 7-9 delete "x"
    private const int NameButton = 0;
    private const int CreateButton = 1;
    private const int FirstItem = 2;
    private const int VisibleItems = 3;
    private const int ViewButton = 5;
    private const int BackButton = 6;
    private const int FirstDelete = 7;
    private const int DeleteOffset = FirstDelete - FirstItem; // from a row to its "x"
    private const int MaxNameLength = 12;

    public Func<string[]> Items;                     // what to list
    public Action<string> Create, Pick, DeleteItem;
    public Action Back;                              // null = no Back button
    public bool UseViewButton;                       // true = hide the list until "View Existing Files" is pressed
    public string EmptyText = "No existing files yet";

    private readonly TextRuntime _name, _title, _listArrow, _info;
    private readonly string _defaultName;
    private readonly bool _deletable;
    private readonly float[] _deleteFade = new float[VisibleItems]; // how visible each "x" is (0 to 1)
    private string[] _items = Array.Empty<string>();
    private string _typed = "";
    private int _scroll;    // how many rows are scrolled off the top
    private bool _showList;

    public string Title { set => _title.Text = value; }

    public PickerDialog(MenuUI ui, string heading, string defaultName, bool deletable = false) : base(ui)
    {
        _defaultName = defaultName;
        _deletable = deletable;
        MessageY = 114; // below the Back button

        Add(new MenuButton(Layer, new Rectangle(10, 14, 130, 40), heading, false, () => Selected = NameButton));
        AddBar("Create", 16, 62, 120, () => Create?.Invoke(_typed));

        for (int i = 0; i < VisibleItems; i++)
        {
            int row = i; // each button needs its own copy
            AddBar("", 154, 33 + i * 20, deletable ? 92 : 120, () => PickRow(row));
        }

        AddBar("View Existing Files", 154, 33, 120, ShowList);
        AddBar("Back", 16, 96, 120, () => Back?.Invoke());

        for (int i = 0; i < VisibleItems; i++)
        {
            int row = i;
            AddBar("x", 250, 33 + i * 20, 24, () => DeleteRow(row));
        }

        _name = MenuUI.AddText(Layer, "", 16, 38);
        _title = MenuUI.AddText(Layer, "Existing :", 154, 14);
        _listArrow = MenuUI.AddText(Layer, ">", 145, 14);
        _info = MenuUI.AddText(Layer, "", 154, 96);
    }

    public override void Open()
    {
        _items = Items?.Invoke() ?? Array.Empty<string>();
        _typed = "";
        Message = "";
        _scroll = 0;
        _showList = !UseViewButton; // the databases list is visible right away
        base.Open();

        if (_items.Length > 0 && _showList) Selected = FirstItem;
    }

    public override void Typed(char c)
    {
        if (c == '\b')
        {
            if (_typed.Length == 0) Back?.Invoke();                 // Backspace on an empty box = go back
            else if (Selected == NameButton) _typed = _typed[..^1];
            return;
        }

        if (Selected != NameButton) return; // only the name box takes text

        if (_typed.Length < MaxNameLength && c < 128 && (char.IsLetterOrDigit(c) || c == ' '))
            _typed += c == ' ' ? '_' : c;                           // a space becomes an underscore
    }

    protected override void PressSelected()
    {
        if (Selected == NameButton) Create?.Invoke(_typed);
        else base.PressSelected();
    }

    protected override void Move(int step)
    {
        int lastRow = FirstItem + VisibleItems - 1;

        // Moving past the first or last visible row scrolls the list instead.
        if (_showList && step > 0 && Selected == lastRow && _scroll + VisibleItems < _items.Length) _scroll++;
        else if (_showList && step < 0 && Selected == FirstItem && _scroll > 0) _scroll--;
        else
        {
            base.Move(step);
            while (Selected >= FirstDelete) base.Move(step); // the "x" buttons are only reached with Left/Right
        }
    }

    // Right = go to the "x" next to the row. Left = go back to the row.
    protected override bool Side(int direction)
    {
        bool onRow = Selected >= FirstItem && Selected < FirstItem + VisibleItems;

        if (direction > 0 && onRow && Buttons[Selected + DeleteOffset].Visible) Selected += DeleteOffset;
        else if (direction < 0 && Selected >= FirstDelete) Selected -= DeleteOffset;
        else return false;

        return true;
    }

    protected override void UpdateContent()
    {
        bool hasItems = _items.Length > 0;

        if (_showList) _scroll = Math.Clamp(_scroll + Ui.Wheel, 0, Math.Max(0, _items.Length - VisibleItems));

        _name.Text = Selected == NameButton ? _typed + "_" : _typed.Length > 0 ? _typed : _defaultName;
        _listArrow.Visible = SelectionVisible && ((Selected >= FirstItem && Selected <= ViewButton) || Selected >= FirstDelete);

        _info.Y = hasItems ? 96 : 36;
        _info.Text = !hasItems
            ? EmptyText
            : _showList && !UseViewButton && _items.Length > VisibleItems ? _items.Length + " files" : "";

        Buttons[ViewButton].Visible = UseViewButton && hasItems && !_showList;
        Buttons[BackButton].Visible = Back != null;

        for (int i = 0; i < VisibleItems; i++)
        {
            int index = _scroll + i;
            bool used = _showList && index < _items.Length;
            MenuButton row = Buttons[FirstItem + i];
            MenuButton delete = Buttons[FirstDelete + i];

            row.Visible = used;
            delete.Visible = used && _deletable;

            // The "x" fades in while the row is hovered or selected.
            bool highlighted = used && (row.Over || delete.Over ||
                (SelectionVisible && (Selected == FirstItem + i || Selected == FirstDelete + i)));
            _deleteFade[i] = MathHelper.Clamp(_deleteFade[i] + (highlighted ? 8f : -8f) * DeltaTime, 0f, 1f);
            delete.Opacity = _deleteFade[i];

            if (used) row.Text = _items[index];
        }
    }

    private void ShowList()
    {
        _showList = true;
        Selected = FirstItem;
    }

    private void PickRow(int row)
    {
        int index = _scroll + row;
        if (index < _items.Length) Pick?.Invoke(_items[index]);
    }

    private void DeleteRow(int row)
    {
        int index = _scroll + row;
        if (index < _items.Length) DeleteItem?.Invoke(_items[index]);
    }
}