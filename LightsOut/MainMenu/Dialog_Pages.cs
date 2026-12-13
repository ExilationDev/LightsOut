using System;
using Gum.Wireframe;

namespace LightsOut.Scripts.Screens.Art_menu;

/// <summary>A page whose buttons just run an action when clicked (New Game, Load Game, Quit).</summary>
public class ButtonPage : MenuPage
{
    private readonly (string Button, Action Click)[] _buttons;

    public ButtonPage(ArtMenu menu, GraphicalUiElement element, params (string, Action)[] buttons)
        : base(menu, element) => _buttons = buttons;

    public override void Update(MenuPointer pointer)
    {
        foreach (var (button, click) in _buttons)
        {
            if (!ButtonClicked(button, pointer)) continue;
            click();
            return; // the click may have changed the page, so stop here
        }
    }
}

/// <summary>Sfx / Music / Vfx on-off buttons (they only change the picture for now) and Back.</summary>
public class SettingsPage : MenuPage
{
    private static readonly string[] Settings = { "SettingsSfx", "SettingsMusic", "SettingsVfx" };

    public SettingsPage(ArtMenu menu, GraphicalUiElement element) : base(menu, element) { }

    public override void Update(MenuPointer pointer)
    {
        foreach (string setting in Settings)
            if (ButtonClicked(setting, pointer)) Toggle(setting);

        if (ButtonClicked("SettingsBack", pointer)) Menu.GoTo(Pages.Home);
    }

    // Swap the "on" text and the "off" text of a setting.
    private void Toggle(string setting)
    {
        GraphicalUiElement on = Find(setting + "Text");
        GraphicalUiElement off = Find(setting + "OffText");
        if (on == null || off == null) return;

        on.Visible = !on.Visible;
        off.Visible = !off.Visible;
    }
}