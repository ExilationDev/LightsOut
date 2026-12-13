using System.Collections.Generic;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;

namespace LightsOut.Scripts.Screens.Art_menu;

// One page of the art menu. The Gum editor makes the look, the page class decides what buttons do.
public abstract class MenuPage
{
    protected readonly ArtMenu Menu;
    private readonly HashSet<string> _over = new HashSet<string>(); // hovered buttons (for the tick sound)
    public GraphicalUiElement Element { get; }

    protected MenuPage(ArtMenu menu, GraphicalUiElement element)
    {
        Menu = menu;
        Element = element;
    }

    public virtual void Show()
    {
        _over.Clear();
        Element.AddToRoot();
    }

    public virtual void Hide() => Element.RemoveFromRoot();

    public abstract void Update(MenuPointer pointer);

    protected GraphicalUiElement Find(string name) => Element.GetGraphicalUiElementByName(name);

    // Swaps the Normal/Selected pictures on hover. Returns true on the click frame.
    protected bool ButtonClicked(string buttonName, MenuPointer pointer)
    {
        bool hovered = pointer.IsOver(Find(buttonName));

        GraphicalUiElement normal = Find(buttonName + "Normal");
        GraphicalUiElement selected = Find(buttonName + "Selected");
        if (normal != null && selected != null)
        {
            normal.Visible = !hovered;
            selected.Visible = hovered;
        }

        if (!hovered) _over.Remove(buttonName);
        else if (_over.Add(buttonName)) MenuButton.PlayTick();

        bool clicked = hovered && pointer.Clicked;
        if (clicked) MenuButton.PlayBlip();
        return clicked;
    }
}