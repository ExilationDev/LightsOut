using System;

namespace LightsOut;

// Keeps quit confirmation actions separate from the shared Gum input logic.
internal static class QuitDialog
{
    internal static void Update(GumMenuController menu, Action quitGame)
    {
        if (menu.UpdateDialogButton("QuitNope")) menu.ShowGumScreen("MainMenu");
        else if (menu.UpdateDialogButton("QuitYes")) quitGame();
    }
}
