using System;
using System.Collections.Generic;
using Gum;
using Gum.Converters;
using Gum.GueDeriving;
using Gum.Managers;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

// References:
// [MG20] MonoGame Ch. 20 - Implementing UI with Gum:
// https://docs.monogame.net/articles/tutorials/building_2d_games/20_implementing_ui_with_gum/index.html
// [MG21] MonoGame Ch. 21 - Customizing Gum UI:
// https://docs.monogame.net/articles/tutorials/building_2d_games/21_customizing_gum_ui/index.html
// [GUM] Gum for MonoGame: https://docs.flatredball.com/gum/code/monogame
// [MG16] MonoGame Ch. 16 - Working with SpriteFonts:
// https://docs.monogame.net/articles/tutorials/building_2d_games/16_working_with_spritefonts/index.html
// [YT20] MonoGame University Ch. 20: https://www.youtube.com/watch?v=yJs9o-SdSC8
// [C#] Microsoft partial classes:
// https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/partial-classes-and-methods

namespace LightsOut.Scripts.UI;

public partial class GumMenu
{
    // [MG20] Runtime references used by the Gum screen.
    private readonly GameConfig config;
    private readonly Color shadowColor;
    private readonly Color textColor;
    private readonly Color iconGlowColor;
    private readonly PixelFont pixelFont = new();
    private readonly Dictionary<(char Character, bool Small), Texture2D> glyphs = new();
    private readonly List<GumButton> buttons = new();
    private GumService gum;
    private ContainerRuntime screen;
    private float animTimer;

    public event Action PlayRequested;
    public event Action QuitRequested;

    public GumMenu(GameConfig config)
    {
        this.config = config;
        // [MG21] Custom Gum styling is loaded from game.json instead of hardcoded.
        shadowColor = GameConfig.ParseColor(config.Menu.ShadowColor);
        textColor = GameConfig.ParseColor(config.Menu.TextColor);
        iconGlowColor = GameConfig.ParseColor(config.Menu.IconGlowColor)
            * config.Menu.IconGlowOpacity;
    }

    public void LoadContent(Game game, ContentManager content)
    {
        // [MG20][GUM] Initialize the shared Gum service once.
        gum = GumService.Default;
        if (!gum.IsInitialized)
        {
            gum.Initialize(game, (string)null);
        }

        // [MG20][GUM] Use the 192x108 scene as Gum's design space.
        gum.CanvasWidth = config.Scene.Width;
        gum.CanvasHeight = config.Scene.Height;
        float zoom = game.Window.ClientBounds.Height / (float)config.Scene.Height;
        gum.EnableZoomToWindow(WindowZoomMode.HeightDominant, zoom);

        // [MG20][GUM] Create the root container for this screen.
        screen = new ContainerRuntime
        {
            Name = "MainMenuScreen",
            Width = config.Scene.Width,
            Height = config.Scene.Height,
            XUnits = GeneralUnitType.PixelsFromSmall,
            YUnits = GeneralUnitType.PixelsFromSmall
        };
        screen.AddToRoot();

        // [MG16] Build pixel-font textures before creating glyph sprites.
        pixelFont.LoadContent(game.GraphicsDevice);
        AddTitle();

        // [MG20] Create every button defined in game.json.
        foreach (MenuButtonConfig definition in config.Menu.Buttons)
        {
            AddButton(content, definition);
        }
    }

    private Texture2D GetGlyph(char character, bool small)
    {
        // [MG16] Normalize the character and skip spaces.
        char upper = char.ToUpperInvariant(character);
        if (upper == ' ')
        {
            return null;
        }

        // [MG16] Cache each glyph texture so it is created only once.
        var key = (upper, small);
        if (!glyphs.TryGetValue(key, out Texture2D texture))
        {
            // [GUM] Runtime glyph textures use the game's GraphicsDevice.
            texture = small
                ? pixelFont.CreateSmallGlyphTexture(upper, gum.Game.GraphicsDevice)
                : pixelFont.CreateGlyphTexture(upper, gum.Game.GraphicsDevice);

            if (texture != null)
            {
                glyphs.Add(key, texture);
            }
        }

        return texture;
    }

    private void HandleClick(MenuAction action)
    {
        // [MG20] Gum button events raise menu actions.
        switch (action)
        {
            case MenuAction.Play:
                PlayRequested?.Invoke();
                break;
            case MenuAction.Quit:
                QuitRequested?.Invoke();
                break;
        }
    }

    private void SetHover(GumButton button, bool hovered)
    {
        // [MG21] Hover styling shows the icon glow.
        button.Hovered = hovered;
        button.IconGlow.Visible = hovered;

        if (hovered)
        {
            return;
        }

        // [MG21] Reset the letter wave when the cursor leaves.
        foreach (GumLetter letter in button.Letters)
        {
            letter.Visual.Y = letter.BaseY;
            letter.Shadow.Y = letter.BaseY + letter.ShadowOffset;
        }
    }

    public void Update(GameTime gameTime)
    {
        // [YT20] Elapsed time drives the hover animation.
        animTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
        UpdateHover();
        // [MG20] Gum must receive Update every frame.
        gum.Update(gameTime);
    }

    // [MG20] Gum draws after the cave background.
    public void Draw() => gum.Draw();

    // [MG20] Remove the Gum screen when leaving the menu.
    public void Hide() => screen.RemoveFromRoot();

    // [C#] Private state classes keep button data out of Game1.
    private sealed class GumButton
    {
        public SpriteRuntime IconGlow;z
        public bool Hovered;
        public readonly List<GumLetter> Letters = new();
    }

    private sealed class GumLetter
    {
        public SpriteRuntime Visual;
        public SpriteRuntime Shadow;
        public float BaseY;
        public float ShadowOffset;
        public int Index;
    }
}
