using System;
using Microsoft.Xna.Framework;

// References:
// [MG21] MonoGame Ch. 21 - Customizing Gum UI:
// https://docs.monogame.net/articles/tutorials/building_2d_games/21_customizing_gum_ui/index.html
// [YT20] MonoGame University Ch. 20: https://www.youtube.com/watch?v=yJs9o-SdSC8

namespace LightsOut.Scripts.UI;

public partial class GumMenu
{
    private void UpdateHover()
    {
        MenuConfig menu = config.Menu;

        foreach (GumButton button in buttons)
        {
            if (!button.Hovered)
            {
                continue;
            }

            foreach (GumLetter letter in button.Letters)
            {
                // [YT20] Sine wave creates the hover bob.
                double wave = Math.Sin(
                    animTimer * menu.HoverSpeed
                    // [MG21] Letter delay makes the wave travel across the label.
                    + letter.Index * menu.HoverLetterDelay);
                int bob = (int)Math.Round(wave * menu.HoverAmplitude * menu.VisualScale);
                // [MG21] Move the shadow with the visible glyph.
                letter.Visual.Y = letter.BaseY + bob;
                letter.Shadow.Y = letter.BaseY + bob + letter.ShadowOffset;
            }
        }
    }
}
