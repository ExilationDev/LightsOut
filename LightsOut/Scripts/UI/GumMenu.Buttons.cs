using System;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

// References:
// [MG16] MonoGame Ch. 16 - Working with SpriteFonts:
// https://docs.monogame.net/articles/tutorials/building_2d_games/16_working_with_spritefonts/index.html
// [MG20] MonoGame Ch. 20 - Implementing UI with Gum:
// https://docs.monogame.net/articles/tutorials/building_2d_games/20_implementing_ui_with_gum/index.html
// [MG21] MonoGame Ch. 21 - Customizing Gum UI:
// https://docs.monogame.net/articles/tutorials/building_2d_games/21_customizing_gum_ui/index.html
// [GUM] Gum for MonoGame: https://docs.flatredball.com/gum/code/monogame
// [YTGUM] Jeremy Swartwood - Gum code-only UI: https://www.youtube.com/watch?v=tvanOY5pLF0
// [C#] Microsoft coding conventions:
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

namespace LightsOut.Scripts.UI;

public partial class GumMenu
{
    private void AddButton(ContentManager content, MenuButtonConfig definition)
    {
        MenuConfig menu = config.Menu;
        // [MG20] Load the icon through the MonoGame Content Pipeline.
        Texture2D iconTexture = content.Load<Texture2D>(definition.IconPath);

        // [MG21] Fit the icon inside its slot without stretching it.
        int slotH = menu.ButtonHeight - menu.IconVerticalPadding * 2;
        float fit = Math.Min(
            (float)menu.IconSlotWidth / iconTexture.Width,
            (float)slotH / iconTexture.Height);
        int iconW = (int)(iconTexture.Width * fit + 0.5f);
        int iconH = (int)(iconTexture.Height * fit + 0.5f);
        int iconX = menu.IconInset + (menu.IconSlotWidth - iconW) / 2;
        int iconY = (menu.ButtonHeight - iconH) / 2;
        int textX = menu.IconInset + menu.IconSlotWidth + menu.IconTextGap;
        int textY = (menu.ButtonHeight - PixelFont.SmallGlyphH + menu.LabelVerticalNudge) / 2;
        int shadowOffset = menu.LabelShadowOffset;

        // [MG16] Measure the label so the hit area wraps icon and text.
        int textW = pixelFont.MeasureSmall(definition.Label);
        int contentX = Math.Min(iconX, textX);
        int contentY = Math.Min(iconY, textY);
        int contentW = Math.Max(iconX + iconW, textX + textW + shadowOffset) - contentX;
        int contentH = Math.Max(
            iconY + iconH,
            textY + PixelFont.SmallGlyphH + shadowOffset) - contentY;
        int scaledW = Math.Max(1, (int)Math.Round(contentW * menu.VisualScale));
        int scaledH = Math.Max(1, (int)Math.Round(contentH * menu.VisualScale));
        float centerX = definition.X + contentX + contentW * 0.5f;
        float centerY = definition.Y + contentY + contentH * 0.5f;

        // [GUM] The container root is also the button hit area.
        ContainerRuntime root = new ContainerRuntime
        {
            Name = definition.Label.Replace(" ", "") + "Button",
            X = (float)Math.Round(centerX - scaledW * 0.5f),
            Y = (float)Math.Round(centerY - scaledH * 0.5f),
            Width = scaledW,
            Height = scaledH,
            ExposeChildrenEvents = true,
            RaiseChildrenEventsOutsideOfBounds = false
        };
        screen.AddChild(root);

        // [GUM] Convert content coordinates to root-local coordinates.
        iconX -= contentX;
        iconY -= contentY;
        textX -= contentX;
        textY -= contentY;

        // [GUM] Normal icon sprite.
        AddSprite(
            root,
            "Icon",
            iconTexture,
            iconX,
            iconY,
            iconW,
            iconH,
            Color.White,
            1);

        // [MG21] A second icon sprite creates the hover glow.
        GumButton button = new GumButton
        {
            IconGlow = AddSprite(
                root,
                "IconGlow",
                iconTexture,
                iconX,
                iconY,
                iconW,
                iconH,
                iconGlowColor,
                2,
                visible: false)
        };

        // [MG16] Create a shadow and visible sprite for each letter.
        for (int letterIndex = 0; letterIndex < definition.Label.Length; letterIndex++)
        {
            Texture2D texture = GetGlyph(definition.Label[letterIndex], true);
            if (texture == null)
            {
                continue;
            }

            int glyphX = textX + letterIndex * PixelFont.SmallAdvance;
            SpriteRuntime shadow = AddSprite(
                root,
                "LetterShadow" + letterIndex,
                texture,
                glyphX + shadowOffset,
                textY + shadowOffset,
                PixelFont.SmallGlyphW,
                PixelFont.SmallGlyphH,
                shadowColor,
                3,
                clearRenderableName: true);
            SpriteRuntime letter = AddSprite(
                root,
                "Letter" + letterIndex,
                texture,
                glyphX,
                textY,
                PixelFont.SmallGlyphW,
                PixelFont.SmallGlyphH,
                textColor,
                4,
                clearRenderableName: true);
            button.Letters.Add(new GumLetter
            {
                Visual = letter,
                Shadow = shadow,
                BaseY = textY,
                ShadowOffset = shadowOffset,
                Index = letterIndex
            });
        }

        // [MG20] Gum cursor events handle hover and click.
        root.RollOver += (sender, args) => SetHover(button, true);
        root.RollOff += (sender, args) => SetHover(button, false);
        root.Click += (sender, args) => HandleClick(definition.Action);

        // [MG21] Apply the configured visual scale after layout.
        foreach (var child in root.Children)
        {
            child.X = (float)Math.Round(child.X * menu.VisualScale);
            child.Y = (float)Math.Round(child.Y * menu.VisualScale);
            child.Width = Math.Max(1f, (float)Math.Round(child.Width * menu.VisualScale));
            child.Height = Math.Max(1f, (float)Math.Round(child.Height * menu.VisualScale));
        }

        // [C#] Save final positions for the hover animation.
        foreach (GumLetter letter in button.Letters)
        {
            letter.BaseY = letter.Visual.Y;
            letter.ShadowOffset = letter.Shadow.Y - letter.Visual.Y;
        }

        buttons.Add(button);
    }
}
