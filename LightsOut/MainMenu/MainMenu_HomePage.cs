using System;
using Gum.GueDeriving;
using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens.Art_menu;

// the home page of the main menu: 4 signs on top of the background
public class MainMenu_HomePage : MainMenu_Pages
{
    private const string BackgroundName = "StartingScreenBackground";

    private readonly MenuSign[] _signs;

    public MainMenu_HomePage(MainMenu_Screen menu, GraphicalUiElement element) : base(menu, element)
    {
        _signs = new MenuSign[]
        {
            new MenuSign(Find("HitArea"), SignNames.NewGame),
            new MenuSign(Find("HitArea1"), SignNames.LoadGame),
            new MenuSign(Find("HitArea2"), SignNames.Settings),
            new MenuSign(Find("HitArea3"), SignNames.Quit),
        };

        HideEditorGlows();
    }

    public GraphicalUiElement Background
    {
        get { return Find(BackgroundName); }
    }

    // the home page stays on the root, so we only show and hide its signs
    public override void Show()
    {
        SetSignsVisible(true);

        foreach (MenuSign sign in _signs)
        {
            sign.Reset();
        }
    }

    public override void Hide()
    {
        SetSignsVisible(false);
    }

    public override void Update(MenuPointer pointer)
    {
        MenuSign clickedSign = null;

        foreach (MenuSign sign in _signs)
        {
            if (sign.Update(pointer))
            {
                clickedSign = sign;
            }
        }

        // open the page after the loop so we don't change pages mid-loop
        if (clickedSign != null)
        {
            OpenPage(clickedSign.PageName);
        }
    }

    // every sign opens a popup (made in code, same look as the Options popup)
    private void OpenPage(string pageName)
    {
        if (pageName == SignNames.NewGame)
        {
            Menu.StartNewGame();
        }
        else if (pageName == SignNames.LoadGame)
        {
            Menu.LoadGame();
        }
        else if (pageName == SignNames.Settings)
        {
            Menu.OpenSettings();
        }
        else
        {
            Menu.QuitGame();
        }
    }

    // leftover glows from the gum editor
    private void HideEditorGlows()
    {
        string[] names = { "IconGlow", "IconGlow1", "IconGlow2", "IconGlow3", "temp" };

        foreach (string name in names)
        {
            GraphicalUiElement glow = Find(name);

            if (glow != null)
            {
                glow.Visible = false;
            }
        }
    }

    // show or hide everything except the background
    private void SetSignsVisible(bool visible)
    {
        GraphicalUiElement screen = Find("MainMenuScreen");

        if (screen == null)
        {
            return;
        }

        foreach (var child in screen.Children)
        {
            if (child.Name != BackgroundName)
            {
                child.Visible = visible;
            }
        }
    }
}

// one sign: its click area, the page it opens and its glow
public class MenuSign
{
    private const int GlowAlpha = 152;

    private readonly GraphicalUiElement _hitArea;
    private readonly GraphicalUiElement _glow;
    private bool _wasHovered;

    public string PageName { get; }

    public MenuSign(GraphicalUiElement hitArea, string pageName)
    {
        _hitArea = hitArea;
        PageName = pageName;
        _glow = CreateGlow();
    }

    public void Reset()
    {
        _wasHovered = false;
        SetGlowVisible(false);
    }

    // hover = glow and tick. Returns true when the sign is clicked.
    public bool Update(MenuPointer pointer)
    {
        bool hovered = pointer.IsOver(_hitArea);
        SetGlowVisible(hovered);

        if (hovered && !_wasHovered)
        {
            MenuButton.PlayTick();
        }

        _wasHovered = hovered;

        bool clicked = hovered && pointer.Clicked;

        if (clicked)
        {
            MenuButton.PlayBlip();
        }

        return clicked;
    }

    private void SetGlowVisible(bool visible)
    {
        if (_glow != null)
        {
            _glow.Visible = visible;
        }
    }

    // makes a bright copy of the sign picture and puts it right above the original
    private GraphicalUiElement CreateGlow()
    {
        if (_hitArea == null)
        {
            return null;
        }

        GraphicalUiElement button = _hitArea.Parent as GraphicalUiElement;

        if (button == null)
        {
            return null;
        }

        GraphicalUiElement picture = FindSignPicture(button);

        if (picture == null)
        {
            return null;
        }

        SpriteRuntime glow = CopyAsGlow(picture);
        int position = button.Children.IndexOf(picture) + 1;
        button.Children.Insert(position, glow);
        return glow;
    }

    // the sign picture is the sprite with "sign" in its name
    private GraphicalUiElement FindSignPicture(GraphicalUiElement button)
    {
        foreach (var child in button.Children)
        {
            bool hasSignName = child.Name != null && child.Name.Contains("sign", StringComparison.OrdinalIgnoreCase);

            if (hasSignName && child.RenderableComponent is Sprite)
            {
                return child;
            }
        }

        return null;
    }

    private SpriteRuntime CopyAsGlow(GraphicalUiElement picture)
    {
        Sprite sprite = (Sprite)picture.RenderableComponent;

        return new SpriteRuntime
        {
            Texture = sprite.Texture,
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
    }
}