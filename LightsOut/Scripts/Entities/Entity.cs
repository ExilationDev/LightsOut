using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;

namespace LightsOut.Scripts.Entities;

/// <summary>
/// An abstract object used to define the entities for the game.
/// </summary>
public abstract class Entity
{
    public EntityData entityData;

    public float entityMaxHealth;
    public float entityHealth;
    public float entitySpeed;
    public float entityDamage;
    public Vector2 entityPosition;

    protected SpriteSheet spriteSheet;
    protected AnimatedSprite animatedSprite;
    protected string currentAnimation;

    /// <summary>
    /// Used to load necessary content before calling Update() and Draw(). Must be called from the main process.
    /// </summary>
    public abstract void LoadContent(ContentManager content, (EntityData entityData, AnimatedSprite animatedSprite) data);

    /// <summary>
    /// Updates every frame. Must be called from the main process.
    /// </summary>
    public abstract void Update(GameTime gameTime);

    /// <summary>
    /// Updates every frame after physics simulation. Must be called from the main process.
    /// </summary>
    public abstract void PostPhysicsUpdate(GameTime gameTime);

    /// <summary>
    /// Draws graphics. Must be called from the main process.
    /// </summary>
    public abstract void Draw(SpriteBatch spriteBatch);
}
