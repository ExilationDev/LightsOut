using System;

namespace LightsOut;

// Keeps the new-game button response separate from the shared Gum input logic.
internal static class NewGameDialog
{
    internal static void Update(GumMenuController menu, Action startGameplay)
    {
        if (menu.UpdateDialogButton("NewGameYes")) startGameplay();
        else if (menu.UpdateDialogButton("NewGameBack")) menu.ShowGumScreen("MainMenu");
    }
}
