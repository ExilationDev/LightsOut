using Gum.GueDeriving;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens.Art_menu;

// the home page of the main menu: 4 signs on top of the background
public class MainMenu_HomePage : MainMenu_Pages
{
    public const string BackgroundName = "StartingScreenBackground";

    // each sign's click area and the page it opens
    private static readonly (string HitArea, string Page)[] Signs =
    {
        ("HitArea",  SignNames.NewGame),
        ("HitArea1", SignNames.LoadGame),
        ("HitArea2", SignNames.Settings),
        ("HitArea3", SignNames.Quit),
    };

    // leftover glows from the gum editor, we hide them
    private static readonly string[] EditorGlows = { "IconGlow", "IconGlow1", "IconGlow2", "IconGlow3", "temp" };

    private const int GlowAlpha = 152;

    private readonly GraphicalUiElement[] _glows = new GraphicalUiElement[Signs.Length];

    private readonly bool[] _wasOver = new bool[Signs.Length]; // for the hover tick sound

    public MainMenu_HomePage(MainMenu menu, GraphicalUiElement element) : base(menu, element)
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
            if (glow != null) glow.Visible = false;
    }

    public override void Hide() => SetSignsVisible(false);

    // hover = glow + tick, click = blip and open the page
    public override void Update(MenuPointer pointer)
    {
        string pageToOpen = null;

        for (int i = 0; i < Signs.Length; i++)
        {
            var sign = Signs[i];
            bool hovered = pointer.IsOver(Find(sign.HitArea));

            GraphicalUiElement glow = _glows[i];
            if (glow != null) glow.Visible = hovered;

            if (hovered && !_wasOver[i]) MenuButton.PlayTick();
            _wasOver[i] = hovered;

            if (hovered && pointer.Clicked)
            {
                MenuButton.PlayBlip();
                pageToOpen = sign.Page;
            }
        }

        // open the page after the loop so we don't change pages mid-loop
        if (pageToOpen == SignNames.LoadGame) Menu.LoadGame();
        else if (pageToOpen != null) Menu.GoTo(pageToOpen);
    }

    // copies the sign sprite as a bright additive one right above it
    private static GraphicalUiElement MakeGlow(GraphicalUiElement hitArea)
    {
        if (hitArea?.Parent is not GraphicalUiElement button) return null;

        // the sign picture = the sprite with "sign" in its name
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

        if (picture == null) return null;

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

        button.Children.Insert(button.Children.IndexOf(picture) + 1, light);
        return light;
    }

    // show/hide everything except the background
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