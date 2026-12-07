namespace LightsOut;

// Keeps the load-game dialog response separate from the shared Gum input logic.
internal static class LoadGameDialog
{
    internal static void Update(GumMenuController menu)
    {
        if (menu.UpdateDialogButton("LoadGameBack")) menu.ShowGumScreen("MainMenu");
    }
}
