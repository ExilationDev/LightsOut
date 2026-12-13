using System.Collections.Generic;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;

namespace LightsOut.Scripts.Screens.Art_menu;

// LEARN MORE (abstract classes and inheritance in C#):
//  - Inheritance in C# OOP - Part 5 (CodeBeauty, YouTube):
//    https://classcentral.com/course/youtube-inheritance-explained-c-oop-practical-programming-tutorial-part-5-336360
//  - Inheritance in C# and .NET (Microsoft Learn): https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/tutorials/inheritance

/// <summary>
/// One page of the art menu (home, new game, load game, settings, quit).
/// Each page is a Gum screen made in the Gum editor; the page class only decides what the buttons do.
/// </summary>
public abstract class MenuPage
{
    protected readonly ArtMenu Menu;
    private readonly HashSet<string> _over = new HashSet<string>(); // buttons under the mouse (for the hover sound)
    public GraphicalUiElement Element { get; }

    protected MenuPage(ArtMenu menu, GraphicalUiElement element)
    {
        Menu = menu;
        Element = element;
    }

    /// <summary>Put the page on the screen.</summary>
    public virtual void Show()
    {
        _over.Clear();
        Element.AddToRoot();
    }

    /// <summary>Take the page off the screen.</summary>
    public virtual void Hide() => Element.RemoveFromRoot();

    /// <summary>Called every frame while this page is the one shown.</summary>
    public abstract void Update(MenuPointer pointer);

    protected GraphicalUiElement Find(string name) => Element.GetGraphicalUiElementByName(name);

    /// <summary>
    /// Shows the "Selected" picture while the mouse is over the button (otherwise the "Normal" one).
    /// Returns true on the frame the button is clicked.
    /// </summary>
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
        else if (_over.Add(buttonName)) MenuButton.PlayTick(); // only when the mouse just arrived

        bool clicked = hovered && pointer.Clicked;
        if (clicked) MenuButton.PlayBlip();
        return clicked;
    }
}