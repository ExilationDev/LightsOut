using Gum.Wireframe;

namespace LightsOut.Scripts.Screens.Art_menu;

// Base class for a page of the main menu (only the home page is left).
// The Gum editor makes the look, the child class decides what the signs do.
public abstract class MainMenu_Pages
{
    protected readonly MainMenu_Screen Menu;

    public GraphicalUiElement Element { get; }

    protected MainMenu_Pages(MainMenu_Screen menu, GraphicalUiElement element)
    {
        Menu = menu;
        Element = element;
    }

    public virtual void Show()
    {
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
}