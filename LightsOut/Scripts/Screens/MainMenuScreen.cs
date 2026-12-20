using Microsoft.Xna.Framework;
using MonoGameLibrary;
using Gum.Forms.Controls;
using MonoGame.Extended.Screens;
using System;

namespace LightsOut.Scripts.Screens;

// this is pretty much useless but i'll put it here anyway
// look for Carl-Geann if you want to read his code
[Obsolete]
public sealed class MainMenuScreen : GameScreen
{

    public MainMenuScreen(Game game) : base(game) { }

    public override void Initialize()
    {
        Button btn = new Button();
        btn.AddToRoot();
        btn.X = 50;
        btn.Y = 50;
        btn.Text = "Geann";

        Button btn2 = new Button();
        btn2.AddToRoot();
        btn2.X = 50;
        btn2.Y = 150;
        btn2.Text = "Shin";

        base.Initialize();
    }

    public override void LoadContent()
    {
        base.LoadContent();
    }

    public override void Update(GameTime gameTime) {
    }

    public override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(Color.CornflowerBlue);
    }
}
