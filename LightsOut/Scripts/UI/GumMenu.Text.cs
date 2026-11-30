using Gum;
using Gum.Converters;
using Gum.DataTypes;
using Gum.GueDeriving;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RenderingLibrary.Graphics;

// References:
// [MG16] MonoGame Ch. 16 - Working with SpriteFonts:
// https://docs.monogame.net/articles/tutorials/building_2d_games/16_working_with_spritefonts/index.html
// [MG20] MonoGame Ch. 20 - Implementing UI with Gum:
// https://docs.monogame.net/articles/tutorials/building_2d_games/20_implementing_ui_with_gum/index.html
// [GUM] Gum for MonoGame: https://docs.flatredball.com/gum/code/monogame
// [YT16] MonoGame University Ch. 16: https://www.youtube.com/watch?v=kYUVs2Ho8F4
// [YTGUM] Jeremy Swartwood - Gum code-only UI: https://www.youtube.com/watch?v=tvanOY5pLF0

namespace LightsOut.Scripts.UI;

public partial class GumMenu
{
    private void AddTitle()
    {
        // [MG16] Center the title using its measured pixel width.
        string text = config.Menu.Title;
        int scale = config.Menu.TitleScale;
        int titleY = config.Menu.TitleY;
        int penX = config.Scene.Width / 2 - pixelFont.Measure(text, scale) / 2;

        // [MG16] Draw one texture per glyph; spaces return null.
        for (int letterIndex = 0; letterIndex < text.Length; letterIndex++)
        {
            Texture2D texture = GetGlyph(text[letterIndex], false);
            if (texture == null)
            {
                continue;
            }

            // [MG16] Advance by a fixed pixel amount for each character.
            int x = penX + letterIndex * PixelFont.Advance * scale;
            // [MG21] Draw a dark shadow behind each title glyph.
            AddSprite(
                screen,
                "TitleShadow" + letterIndex,
                texture,
                x + scale,
                titleY + scale,
                PixelFont.GlyphW * scale,
                PixelFont.GlyphH * scale,
                shadowColor,
                1,
                clearRenderableName: true);
            // [MG21] Draw the visible title glyph over the shadow.
            AddSprite(
                screen,
                "TitleLetter" + letterIndex,
                texture,
                x,
                titleY,
                PixelFont.GlyphW * scale,
                PixelFont.GlyphH * scale,
                textColor,
                2,
                clearRenderableName: true);
        }
    }

    private SpriteRuntime AddSprite(
        InteractiveGue parent,
        string name,
        Texture2D texture,
        float x,
        float y,
        float width,
        float height,
        Color color,
        float z,
        bool visible = true,
        bool clearRenderableName = false)
    {
        // [GUM][YTGUM] SpriteRuntime is Gum's image object.
        SpriteRuntime sprite = new SpriteRuntime(true, false)
        {
            Name = name,
            Texture = texture,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            // [GUM] Absolute units keep positions in scene pixels.
            WidthUnits = DimensionUnitType.Absolute,
            HeightUnits = DimensionUnitType.Absolute,
            Color = color,
            Visible = visible,
            Z = z
        };
        // [GUM] Attach the sprite to its parent container.
        parent.AddChild(sprite);

        if (clearRenderableName)
        {
            // [GUM] Generated glyphs do not need a renderable debug name.
            ((Sprite)sprite.RenderableComponent).Name = null;
        }

        return sprite;
    }
}
