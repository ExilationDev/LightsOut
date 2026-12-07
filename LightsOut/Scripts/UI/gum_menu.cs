using LightsOut.Scripts;
using System;
using System.Collections.Generic;
using System.IO;
using Gum;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;

namespace LightsOut;

// Owns the editor-authored Gum screens and routes pointer clicks to their dialogs.
internal sealed class GumMenuController
{
    private readonly Game1 game;
    private readonly GameConfig config;
    private readonly Action startGameplay;
    private readonly Action quitGame;
    private readonly Dictionary<string, Gum.Wireframe.GraphicalUiElement> gumScreens = new();
    private Gum.Wireframe.GraphicalUiElement menuScreen;
    private Gum.Wireframe.GraphicalUiElement activeDialog;
    private Gum.Wireframe.GraphicalUiElement activeScreen;
    private string activeScreenName;
    private bool menuIsOnRoot;
    private Vector2 pointerOnCanvas;
    private bool primaryClick;
    private bool primaryDown;
    private StartingScreenAnimation startingScreenAnimation;

    private Gum.GumService GumUI => Gum.GumService.Default;

    public GumMenuController(Game1 game, GameConfig config, Action startGameplay, Action quitGame)
    {
        this.game = game;
        this.config = config;
        this.startGameplay = startGameplay;
        this.quitGame = quitGame;
    }

    public void Initialize()
    {
        string projectPath = Path.Combine(AppContext.BaseDirectory, "Gum", "MainMenu.gumx");
        var project = GumUI.Initialize(game, projectPath);
        GumUI.ContentLoader.XnaContentManager = Core.Content;

        GumUI.CanvasWidth = project.DefaultCanvasWidth;
        GumUI.CanvasHeight = project.DefaultCanvasHeight;
        float zoom = Math.Min(
            ((Game)game).GraphicsDevice.Viewport.Width / GumUI.CanvasWidth,
            ((Game)game).GraphicsDevice.Viewport.Height / GumUI.CanvasHeight);
        GumUI.EnableZoomToWindow(WindowZoomMode.HeightDominant, zoom);

        foreach (var screen in project.Screens)
        {
            gumScreens.Add(screen.Name, screen.ToGraphicalUiElement());
        }

        ShowGumScreen("MainMenu");
        game.IsMouseVisible = true;
    }

    public void LoadContent()
    {
        Texture2D backgroundSheet = Core.Content.Load<Texture2D>(config.Menu.BackgroundPath);
        var background = menuScreen.GetGraphicalUiElementByName("StartingScreenBackground");
        startingScreenAnimation = new StartingScreenAnimation(
            background,
            backgroundSheet.Width,
            config.Scene.Width,
            config.Menu.BackgroundFrameSeconds);
    }

    public void Update(GameTime gameTime)
    {
        startingScreenAnimation?.Update(gameTime);
        GumUI.Update(gameTime);
        UpdatePointerInput();
        UpdateGumInput();
    }

    public void Draw() => GumUI.Draw();

    public void Hide()
    {
        activeDialog?.RemoveFromRoot();
        menuScreen?.RemoveFromRoot();
        activeDialog = null;
        activeScreen = null;
        menuIsOnRoot = false;
        game.IsMouseVisible = false;
    }

    internal void ShowGumScreen(string screenName)
    {
        if (!gumScreens.TryGetValue(screenName, out var screen)) return;

        activeDialog?.RemoveFromRoot();
        activeDialog = null;
        activeScreenName = screenName;

        if (!menuIsOnRoot)
        {
            menuScreen = gumScreens["MainMenu"];
            menuScreen.AddToRoot();
            menuIsOnRoot = true;
        }

        if (screenName == "MainMenu")
        {
            SetMainMenuContentVisible(true);
            activeScreen = menuScreen;
            return;
        }

        SetMainMenuContentVisible(false);
        activeDialog = screen;
        activeScreen = activeDialog;
        activeDialog.AddToRoot();
    }

    private void SetMainMenuContentVisible(bool visible)
    {
        var mainMenu = menuScreen?.GetGraphicalUiElementByName("MainMenuScreen");
        if (mainMenu == null) return;

        foreach (var child in mainMenu.Children)
        {
            if (child.Name != "StartingScreenBackground") child.Visible = visible;
        }
    }

    private void UpdateGumInput()
    {
        if (activeScreenName == "MainMenu")
        {
            if (UpdateMenuSign("HitArea", "IconGlow", "NewGame")) return;
            if (UpdateMenuSign("HitArea1", "IconGlow1", "LoadGame")) return;
            if (UpdateMenuSign("HitArea2", "IconGlow2", "Settings")) return;
            UpdateMenuSign("HitArea3", "IconGlow3", "Quit");
            return;
        }

        switch (activeScreenName)
        {
            case "NewGame":
                NewGameDialog.Update(this, startGameplay);
                break;
            case "LoadGame":
                LoadGameDialog.Update(this);
                break;
            case "Settings":
                SettingsDialog.Update(this);
                break;
            case "Quit":
                QuitDialog.Update(this, quitGame);
                break;
        }
    }

    private void UpdatePointerInput()
    {
        MouseState mouse = Mouse.GetState();
        var viewport = ((Game)game).GraphicsDevice.Viewport;
        float scale = Math.Min(viewport.Width / GumUI.CanvasWidth, viewport.Height / GumUI.CanvasHeight);
        if (scale <= 0) return;

        float offsetX = (viewport.Width - GumUI.CanvasWidth * scale) / 2f;
        float offsetY = (viewport.Height - GumUI.CanvasHeight * scale) / 2f;
        pointerOnCanvas = new Vector2((mouse.X - offsetX) / scale, (mouse.Y - offsetY) / scale);

        bool isDown = mouse.LeftButton == ButtonState.Pressed;
        primaryClick = isDown && !primaryDown;
        primaryDown = isDown;
    }

    private bool IsPointerOver(string elementName)
    {
        var element = activeScreen?.GetGraphicalUiElementByName(elementName);
        return element != null
            && pointerOnCanvas.X >= element.AbsoluteLeft && pointerOnCanvas.X <= element.AbsoluteRight
            && pointerOnCanvas.Y >= element.AbsoluteTop && pointerOnCanvas.Y <= element.AbsoluteBottom;
    }

    // Button Hover detect method
    private bool UpdateMenuSign(string hitAreaName, string glowName, string screenName)
    {
        bool isHovered = IsPointerOver(hitAreaName);
        var glow = activeScreen?.GetGraphicalUiElementByName(glowName);
        if (glow != null) glow.Visible = isHovered;

        if (isHovered && primaryClick)
        {
            ShowGumScreen(screenName);
            return true;
        }

        return false;
    }

    internal bool UpdateDialogButton(string buttonName)
    {
        bool isHovered = IsPointerOver(buttonName);
        var normal = activeScreen?.GetGraphicalUiElementByName(buttonName + "Normal");
        var selected = activeScreen?.GetGraphicalUiElementByName(buttonName + "Selected");

        if (normal != null && selected != null)
        {
            normal.Visible = !isHovered;
            selected.Visible = isHovered;
        }

        return isHovered && primaryClick;
    }

    internal void ToggleSetting(string settingName)
    {
        var onText = activeScreen?.GetGraphicalUiElementByName(settingName + "Text");
        var offText = activeScreen?.GetGraphicalUiElementByName(settingName + "OffText");
        if (onText == null || offText == null) return;

        onText.Visible = !onText.Visible;
        offText.Visible = !offText.Visible;
    }
}
