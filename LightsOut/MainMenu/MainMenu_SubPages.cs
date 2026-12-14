using System;
using Gum.Wireframe;

namespace LightsOut.Scripts.Screens.Art_menu;

// A page whose buttons just run an action (New Game, Load Game, Quit).
public class ButtonPage : MainMenu_Pages
{
    private readonly (string Button, Action Click)[] _buttons;

    public ButtonPage(MainMenu menu, GraphicalUiElement element, params (string, Action)[] buttons)
        : base(menu, element) => _buttons = buttons;

    public override void Update(MenuPointer pointer)
    {
        foreach (var (button, click) in _buttons)
        {
            if (!ButtonClicked(button, pointer)) continue;
            click();
            return; // the click may change the page
        }
    }
}

// Sfx / Music / Vfx toggles (picture only for now) and Back.
public class SettingsPage : MainMenu_Pages
{
    private static readonly string[] Settings = { "SettingsSfx", "SettingsMusic", "SettingsVfx" };

    public SettingsPage(MainMenu menu, GraphicalUiElement element) : base(menu, element) { }

    public override void Update(MenuPointer pointer)
    {
        foreach (string setting in Settings)
            if (ButtonClicked(setting, pointer)) Toggle(setting);

        if (ButtonClicked("SettingsBack", pointer)) Menu.GoTo(SignNames.Home);
    }

    // Swap the "on" and "off" texts
    private void Toggle(string setting)
    {
        GraphicalUiElement on = Find(setting + "Text");
        GraphicalUiElement off = Find(setting + "OffText");
        if (on == null || off == null) return;

        on.Visible = !on.Visible;
        off.Visible = !off.Visible;
    }
}