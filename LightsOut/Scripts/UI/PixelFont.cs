using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

// References:
// [MG16] MonoGame Ch. 16 - Working with SpriteFonts:
// https://docs.monogame.net/articles/tutorials/building_2d_games/16_working_with_spritefonts/index.html
// [YT16] MonoGame University Ch. 16: https://www.youtube.com/watch?v=kYUVs2Ho8F4
// [GUM] Gum uses bitmap fonts; this custom atlas follows the same glyph-texture concept:
// https://docs.flatredball.com/gum/code/monogame
// Note: the glyph patterns and atlas code below are original to this project.

namespace LightsOut.Scripts.UI
{
    // i add here: a tiny 5x7 pixel font so the menu text matches the pixel art.
    // the glyphs are built into one texture in code, so you don't need a font file;
    public class PixelFont
    {
        // i add here: big letters use a 5-pixel-wide, 7-pixel-tall grid.
        public const int GlyphW = 5;
        public const int GlyphH = 7;
        public const int Advance = 6; // 5 pixel letter + 1 pixel gap;

        // i add here: a smaller 3x5 set, used for the little button labels;
        public const int SmallGlyphW = 3;
        public const int SmallGlyphH = 5;
        public const int SmallAdvance = 4; // 3 pixel letter + 1 pixel gap;

        // each glyph is 7 rows of 5 chars: 1 = pixel on, 0 = off;
        // [MG16] Original 5x7 glyph data; SpriteFont docs explain the glyph-atlas concept.
        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
            ['C'] = new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" },
            ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
            ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
            ['G'] = new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01110" },
            ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['I'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
            ['J'] = new[] { "00111", "00010", "00010", "00010", "00010", "10010", "01100" },
            ['K'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
            ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
            ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
            ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
            ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            ['Q'] = new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" },
            ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
            ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
            ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
            ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
            ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" },
            ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
            ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
            ['Z'] = new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" },
            ['0'] = new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
            ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            ['2'] = new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
            ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
            ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            ['5'] = new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            ['6'] = new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" },
            ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" },
            ['!'] = new[] { "00100", "00100", "00100", "00100", "00100", "00000", "00100" },
        };

        // i add here: the small glyphs - 5 rows of 3 chars each;
        // [MG16] Original 3x5 glyph data for the smaller button labels.
        static readonly Dictionary<char, string[]> SmallGlyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "010", "101", "111", "101", "101" },
            ['B'] = new[] { "110", "101", "110", "101", "110" },
            ['C'] = new[] { "011", "100", "100", "100", "011" },
            ['D'] = new[] { "110", "101", "101", "101", "110" },
            ['E'] = new[] { "111", "100", "110", "100", "111" },
            ['F'] = new[] { "111", "100", "110", "100", "100" },
            ['G'] = new[] { "011", "100", "101", "101", "011" },
            ['H'] = new[] { "101", "101", "111", "101", "101" },
            ['I'] = new[] { "111", "010", "010", "010", "111" },
            ['J'] = new[] { "001", "001", "001", "101", "010" },
            ['K'] = new[] { "101", "101", "110", "101", "101" },
            ['L'] = new[] { "100", "100", "100", "100", "111" },
            ['M'] = new[] { "101", "111", "111", "101", "101" },
            ['N'] = new[] { "101", "111", "101", "101", "101" },
            ['O'] = new[] { "010", "101", "101", "101", "010" },
            ['P'] = new[] { "110", "101", "110", "100", "100" },
            ['Q'] = new[] { "010", "101", "101", "011", "001" },
            ['R'] = new[] { "110", "101", "110", "101", "101" },
            ['S'] = new[] { "011", "100", "010", "001", "110" },
            ['T'] = new[] { "111", "010", "010", "010", "010" },
            ['U'] = new[] { "101", "101", "101", "101", "111" },
            ['V'] = new[] { "101", "101", "101", "101", "010" },
            ['W'] = new[] { "101", "101", "101", "111", "111" },
            ['X'] = new[] { "101", "101", "010", "101", "101" },
            ['Y'] = new[] { "101", "101", "010", "010", "010" },
            ['Z'] = new[] { "111", "001", "010", "100", "111" },
            ['0'] = new[] { "111", "101", "101", "101", "111" },
            ['1'] = new[] { "010", "110", "010", "010", "111" },
            ['2'] = new[] { "110", "001", "010", "100", "111" },
            ['3'] = new[] { "110", "001", "010", "001", "110" },
            ['4'] = new[] { "101", "101", "111", "001", "001" },
            ['5'] = new[] { "111", "100", "110", "001", "110" },
            ['6'] = new[] { "011", "100", "110", "101", "010" },
            ['7'] = new[] { "111", "001", "010", "010", "010" },
            ['8'] = new[] { "010", "101", "010", "101", "010" },
            ['9'] = new[] { "010", "101", "011", "001", "110" },
            ['!'] = new[] { "010", "010", "010", "000", "010" },
        };

        // [MG16] Atlases store glyph pixels; lookups map characters to atlas indexes.
        Texture2D atlas;
        readonly Dictionary<char, int> indices = new Dictionary<char, int>();
        Texture2D smallAtlas;
        readonly Dictionary<char, int> smallIndices = new Dictionary<char, int>();

        public void LoadContent(GraphicsDevice device)
        {
            // [MG16] Build both atlases once when the menu loads.
            atlas = CreateAtlas(device, Glyphs, GlyphW, GlyphH, indices);
            smallAtlas = CreateAtlas(device, SmallGlyphs, SmallGlyphW, SmallGlyphH, smallIndices);
        }

        private static Texture2D CreateAtlas(
            GraphicsDevice device,
            Dictionary<char, string[]> glyphs,
            int glyphWidth,
            int glyphHeight,
            Dictionary<char, int> lookup)
        {
            // [MG16] Create one texture large enough for every glyph.
            Texture2D texture = new Texture2D(device, glyphWidth * glyphs.Count, glyphHeight);
            Color[] pixels = new Color[texture.Width * texture.Height];
            lookup.Clear();

            int index = 0;
            foreach (KeyValuePair<char, string[]> glyph in glyphs)
            {
                lookup[glyph.Key] = index;
                // [MG16] Copy each glyph pattern into the atlas.
                for (int y = 0; y < glyphHeight; y++)
                {
                    string row = glyph.Value[y];
                    for (int x = 0; x < glyphWidth; x++)
                    {
                        if (row[x] == '1')
                        {
                            pixels[y * texture.Width + index * glyphWidth + x] = Color.White;
                        }
                    }
                }

                index++;
            }

            // [MG16] Upload the pixel array to the GPU.
            texture.SetData(pixels);
            return texture;
        }

        // [MG16] Return one glyph's rectangle inside the atlas; Empty means unknown.
        public Rectangle GetGlyphSource(char c)
        {
            char upper = char.ToUpperInvariant(c);
            if (!indices.TryGetValue(upper, out int index))
            {
                return Rectangle.Empty;
            }
            return new Rectangle(index * GlyphW, 0, GlyphW, GlyphH);
        }

        // [MG16] Return one small glyph's rectangle inside the small atlas.
        public Rectangle GetSmallGlyphSource(char c)
        {
            char upper = char.ToUpperInvariant(c);
            if (!smallIndices.TryGetValue(upper, out int index))
            {
                return Rectangle.Empty;
            }
            return new Rectangle(index * SmallGlyphW, 0, SmallGlyphW, SmallGlyphH);
        }

        // [GUM] Extract one large glyph into its own Texture2D for Gum.
        public Texture2D CreateGlyphTexture(char c, GraphicsDevice device)
        {
            return CreateGlyphTexture(atlas, GetGlyphSource(c), device);
        }

        // [GUM] Extract one small glyph into its own Texture2D for Gum.
        public Texture2D CreateSmallGlyphTexture(char c, GraphicsDevice device)
        {
            return CreateGlyphTexture(smallAtlas, GetSmallGlyphSource(c), device);
        }

        private static Texture2D CreateGlyphTexture(Texture2D sourceTexture, Rectangle source, GraphicsDevice device)
        {
            if (source.IsEmpty)
            {
                return null;
            }

            // [MG16] Read the glyph pixels from the atlas.
            Texture2D texture = new Texture2D(device, source.Width, source.Height);
            Color[] pixels = new Color[source.Width * source.Height];
            sourceTexture.GetData(0, source, pixels, 0, pixels.Length);
            // [MG16] Upload those pixels to a new glyph texture.
            texture.SetData(pixels);
            return texture;
        }

        // [MG16] Calculate text width from advance and scale.
        public int Measure(string text, int textScale)
        {
            return text.Length * Advance * textScale - textScale;
        }

        // [MG16] Calculate small-label width with the same atlas concept.
        public int MeasureSmall(string text, int advance = SmallAdvance, int glyphWidth = SmallGlyphW)
        {
            return text.Length * advance - (advance - glyphWidth);
        }
    }
}