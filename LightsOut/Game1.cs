using Gum;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGameLibrary;

namespace LightsOut;

// note to others: stop using MonoGameLibrary it is deprecated
// but for some reason, their commits keep removing the [Obsolete] tags
public class Game1 : Core
{
    public static KeyboardStateExtended KeyboardStateExtended { get; private set; }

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
        ContentTypeReaderManager.AddTypeCreator(
            typeof(EntityDataReader).FullName,
            () => new EntityDataReader()
        );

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
        KeyboardStateExtended = KeyboardExtended.GetState();
    }

    protected override void Draw(GameTime gameTime)
    {
        // this shit used to fuck me up
        // GumUI.Draw();
        base.Draw(gameTime);
        GumUI.Draw();
    }
}