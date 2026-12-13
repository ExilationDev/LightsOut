using Gum.GueDeriving;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens.Art_menu;

/// <summary>
/// The main menu: four signs (New Game, Load Game, Settings, Quit) on top of the animated background.
/// The background stays on screen behind the other pages, so showing / hiding only touches the signs.
/// </summary>
public class HomePage : MenuPage
{
    public const string BackgroundName = "StartingScreenBackground";

    // sign = the invisible click area + the page it opens
    private static readonly (string HitArea, string Page)[] Signs =
    {
        ("HitArea",  Pages.NewGame),
        ("HitArea1", Pages.LoadGame),
        ("HitArea2", Pages.Settings),
        ("HitArea3", Pages.Quit),
    };

    // glows made by hand in the Gum editor: not used any more, so they are always hidden
    private static readonly string[] EditorGlows = { "IconGlow", "IconGlow1", "IconGlow2", "IconGlow3", "temp" };

    private const int GlowAlpha = 152; // 0 = no glow, 255 = strongest

    private readonly GraphicalUiElement[] _glows = new GraphicalUiElement[Signs.Length];

    private readonly bool[] _wasOver = new bool[Signs.Length]; // hovered last frame (for the hover sound)

    public HomePage(ArtMenu menu, GraphicalUiElement element) : base(menu, element)
    {
        for (int i = 0; i < Signs.Length; i++) _glows[i] = MakeGlow(Find(Signs[i].HitArea));

        foreach (string name in EditorGlows)
        {
            GraphicalUiElement old = Find(name);
            if (old != null) old.Visible = false;
        }
    }

    public GraphicalUiElement Background => Find(BackgroundName);

    public override void Show()
    {
        SetSignsVisible(true);
        System.Array.Clear(_wasOver);
        foreach (var glow in _glows)
            if (glow != null) glow.Visible = false; // only shown while hovered
    }

    public override void Hide() => SetSignsVisible(false);

    public override void Update(MenuPointer pointer)
    {
        string pageToOpen = null;

        for (int i = 0; i < Signs.Length; i++)
        {
            var sign = Signs[i];
            bool hovered = pointer.IsOver(Find(sign.HitArea));

            GraphicalUiElement glow = _glows[i];
            if (glow != null) glow.Visible = hovered;

            if (hovered && !_wasOver[i]) MenuButton.PlayTick(); // same sounds as the database menu
            _wasOver[i] = hovered;

            if (hovered && pointer.Clicked)
            {
                MenuButton.PlayBlip();
                pageToOpen = sign.Page;
            }
        }

        if (pageToOpen == Pages.LoadGame) Menu.LoadGame(); // straight into the game
        else if (pageToOpen != null) Menu.GoTo(pageToOpen);
    }

    // Makes a new bright copy of the sign picture that sits next to the click area, and draws it on top.
    private static GraphicalUiElement MakeGlow(GraphicalUiElement hitArea)
    {
        if (hitArea?.Parent is not GraphicalUiElement button) return null;

        // the sign picture is the sprite with "sign" in its name ("new game sign", "quit_sign", ...)
        GraphicalUiElement picture = null;
        foreach (var child in button.Children)
        {
            if (child.Name != null && child.Name.Contains("sign", System.StringComparison.OrdinalIgnoreCase)
                && child.RenderableComponent is Sprite)
            {
                picture = child;
                break;
            }
        }

        if (picture == null)
        {
            System.Diagnostics.Debug.WriteLine("[HomePage] no sign picture in " + button.Name);
            return null;
        }

        var light = new SpriteRuntime
        {
            Texture = ((Sprite)picture.RenderableComponent).Texture,
            TextureAddress = picture.TextureAddress,
            TextureLeft = picture.TextureLeft,
            TextureTop = picture.TextureTop,
            TextureWidth = picture.TextureWidth,
            TextureHeight = picture.TextureHeight,

            XUnits = picture.XUnits,
            YUnits = picture.YUnits,
            XOrigin = picture.XOrigin,
            YOrigin = picture.YOrigin,
            X = picture.X,
            Y = picture.Y,
            WidthUnits = picture.WidthUnits,
            HeightUnits = picture.HeightUnits,
            Width = picture.Width,
            Height = picture.Height,
            Rotation = picture.Rotation,

            Blend = Gum.RenderingLibrary.Blend.Additive,
            Color = Microsoft.Xna.Framework.Color.White,
            Alpha = GlowAlpha,
            Visible = false,
        };

        button.Children.Insert(button.Children.IndexOf(picture) + 1, light); // right above the sign
        return light;
    }

    // Everything except the background.
    private void SetSignsVisible(bool visible)
    {
        GraphicalUiElement screen = Find("MainMenuScreen");
        if (screen == null) return;

        foreach (var child in screen.Children)
        {
            if (child.Name != BackgroundName) child.Visible = visible;
        }
    }
}