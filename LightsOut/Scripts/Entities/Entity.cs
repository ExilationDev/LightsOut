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

    protected const float PixelsPerTile = 16f;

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

    /// <summary>
    /// What a save remembers about this entity.
    /// </summary>
    public virtual EntityProgress GetProgress()
    {
        return new EntityProgress(entityPosition.X, entityPosition.Y, entityHealth);
    }

    /// <summary>
    /// Puts the saved state back. Children also move their physics body or open themselves.
    /// </summary>
    public virtual void SetProgress(EntityProgress progress)
    {
        entityHealth = progress.Health;
        entityPosition = new Vector2(progress.X, progress.Y);
    }
}

// saved state of one entity: where it stands, its health, and if it is open (chests)
public record EntityProgress(float X, float Y, float Health, bool Open = false);