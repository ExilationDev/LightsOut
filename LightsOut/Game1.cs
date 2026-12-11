using LightsOut.Scripts.Screens;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;
using MonoGame.Extended.Input;
using MonoGameLibrary;
using Gum;

namespace LightsOut;

public class Game1 : Core
{

    private ScreenManager screenManager;
    private GumService GumUI => GumService.Default;

    public Game1() : base("Lights Out", 1920, 1080, false)
    {
        Window.AllowUserResizing = true;

        screenManager = new ScreenManager();
        Components.Add(screenManager);
    }

    protected override void Initialize()
    {
        base.Initialize();
        GumUI.Initialize(this, Gum.Forms.DefaultVisualsVersion.V3);
        screenManager.ShowScreen(new GameplayScreen(Instance));
    }

    protected override void LoadContent()
    {
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardExtended.Update();
        GumUI.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        GumUI.Draw();
    }
}