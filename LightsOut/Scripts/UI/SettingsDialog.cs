namespace LightsOut;

// Keeps settings toggles separate from the shared Gum input logic.
internal static class SettingsDialog
{
    internal static void Update(GumMenuController menu)
    {
        if (menu.UpdateDialogButton("SettingsSfx")) menu.ToggleSetting("SettingsSfx");
        if (menu.UpdateDialogButton("SettingsMusic")) menu.ToggleSetting("SettingsMusic");
        if (menu.UpdateDialogButton("SettingsVfx")) menu.ToggleSetting("SettingsVfx");
        if (menu.UpdateDialogButton("SettingsBack")) menu.ShowGumScreen("MainMenu");
    }
}
