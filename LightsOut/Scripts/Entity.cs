using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;

// References:
// [MGSPRITESHEET] MonoGame.Extended - Spritesheet:
// https://www.monogameextended.net/docs/features/2d-animations/spritesheet/
// [MGANIMATEDSPRITE] MonoGame.Extended - AnimatedSprite:
// https://www.monogameextended.net/docs/features/2d-animations/animatedsprite/
// [MGANIM] MonoGame - Animating a Sprite:
// https://docs.monogame.net/articles/getting_to_know/howto/graphics/HowTo_Animate_Sprite.html
// [C#] Microsoft coding conventions:
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

namespace LightsOut.Scripts;

public abstract class Entity
{
    // [C#] Shared entity state lives here so Player can inherit it instead of duplicating it.
    protected float entitySpeed;
    protected Vector2 entityPosition;

    protected Entity(float speed)
    {
        // [C#] Speed is supplied by the concrete entity's configuration.
        entitySpeed = speed;
    }

    // [MGSPRITESHEET][MGANIMATEDSPRITE] Shared animation state used by sprite-based entities.
    protected SpriteSheet spriteSheet;
    protected AnimatedSprite animatedSprite;
    protected string currentAnimation;

    // [C#] Abstract methods define the lifecycle every concrete entity must implement.
    public abstract void LoadContent(ContentManager content);
    public abstract void Update(GameTime gameTime);
    public abstract void Draw(SpriteBatch spriteBatch);
}
