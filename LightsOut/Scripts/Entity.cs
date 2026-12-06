using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;

namespace LightsOut.Scripts;

public abstract class Entity
{
    protected float entitySpeed;
    protected Vector2 entityPosition;

    protected Entity(float speed)
    {
        entitySpeed = speed;
    }

    protected SpriteSheet spriteSheet;
    protected AnimatedSprite animatedSprite;
    protected string currentAnimation;

    public abstract void LoadContent(ContentManager content);
    public abstract void Update(GameTime gameTime);
    public abstract void Draw(SpriteBatch spriteBatch);
}
