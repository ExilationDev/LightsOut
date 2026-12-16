using System.Collections.Generic;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;

namespace LightsOut.Scripts.Screens.Art_menu;

// Base class for one page of the main menu.
// The Gum editor makes the look, each child class decides what the buttons do.
public abstract class MainMenu_Pages
{
    protected readonly MainMenu_Screen Menu;

    // buttons the mouse is currently on (so the tick sound plays only once)
    private readonly HashSet<string> _hoveredButtons = new HashSet<string>();

    public GraphicalUiElement Element { get; }

    protected MainMenu_Pages(MainMenu_Screen menu, GraphicalUiElement element)
    {
        Menu = menu;
        Element = element;
    }

    public virtual void Show()
    {
        _hoveredButtons.Clear();
        Element.AddToRoot();
    }

    public virtual void Hide()
    {
        Element.RemoveFromRoot();
    }

    public abstract void Update(MenuPointer pointer);

    protected GraphicalUiElement Find(string name)
    {
        return Element.GetGraphicalUiElementByName(name);
    }

    // Handles hover pictures and sounds. Returns true when the button is clicked.
    protected bool ButtonClicked(string buttonName, MenuPointer pointer)
    {
        bool hovered = pointer.IsOver(Find(buttonName));

        ShowHoverPicture(buttonName, hovered);
        PlayHoverSound(buttonName, hovered);

        bool clicked = hovered && pointer.Clicked;

        if (clicked)
        {
            MenuButton.PlayBlip();
        }

        return clicked;
    }

    // swaps the Normal and Selected pictures
    private void ShowHoverPicture(string buttonName, bool hovered)
    {
        GraphicalUiElement normal = Find(buttonName + "Normal");
        GraphicalUiElement selected = Find(buttonName + "Selected");

        if (normal == null || selected == null)
        {
            return;
        }

        normal.Visible = !hovered;
        selected.Visible = hovered;
    }

    // tick only on the first frame the mouse is on the button
    private void PlayHoverSound(string buttonName, bool hovered)
    {
        if (!hovered)
        {
            _hoveredButtons.Remove(buttonName);
            return;
        }

        bool justEntered = _hoveredButtons.Add(buttonName);

        if (justEntered)
        {
            MenuButton.PlayTick();
        }
    }
}
