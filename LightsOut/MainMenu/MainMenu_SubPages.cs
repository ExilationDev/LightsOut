using System;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;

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

// Sfx / Music / Vfx on-off switches (they really change GameSession) and Back.
public class SettingsPage : MainMenu_Pages
{
    private static readonly string[] Settings = { "SettingsSfx", "SettingsMusic", "SettingsVfx" };

    public SettingsPage(MainMenu menu, GraphicalUiElement element) : base(menu, element) { }

    // Show the real saved state every time the page opens
    public override void Show()
    {
        base.Show();
        foreach (string setting in Settings) ShowState(setting);
    }

    public override void Update(MenuPointer pointer)
    {
        foreach (string setting in Settings)
            if (ButtonClicked(setting, pointer)) Toggle(setting);

        if (ButtonClicked("SettingsBack", pointer)) Menu.GoTo(SignNames.Home);
    }

    private static bool IsOn(string setting) => setting switch
    {
        "SettingsSfx" => GameSession.SfxEnabled,
        "SettingsMusic" => GameSession.MusicEnabled,
        _ => GameSession.VfxEnabled,
    };

    private static void SetOn(string setting, bool value)
    {
        if (setting == "SettingsSfx") GameSession.SfxEnabled = value;
        else if (setting == "SettingsMusic") GameSession.MusicEnabled = value; // MenuMusic fades to silence
        else GameSession.VfxEnabled = value;
    }

    private void Toggle(string setting)
    {
        SetOn(setting, !IsOn(setting));
        ShowState(setting);
    }

    // "...Text" = shown when on, "...OffText" = shown when off
    private void ShowState(string setting)
    {
        GraphicalUiElement on = Find(setting + "Text");
        GraphicalUiElement off = Find(setting + "OffText");
        if (on == null || off == null) return;

        bool isOn = IsOn(setting);
        on.Visible = isOn;
        off.Visible = !isOn;
    }
}