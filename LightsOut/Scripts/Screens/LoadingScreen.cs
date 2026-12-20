using System;
using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;

namespace LightsOut.Scripts.Screens;

// this is pretty much useless but i'll put it here anyway
// look for Carl-Geann if you want to read his code
[Obsolete]
public sealed class LoadingScreen : GameScreen
{
    public LoadingScreen(Game game) : base(game) { }

    public override void Initialize()
    {
        base.Initialize();
    }

    public override void LoadContent()
    {
        base.LoadContent();
    }

    public override void Update(GameTime gameTime) { }

    public override void Draw(GameTime gameTime) { }
}
