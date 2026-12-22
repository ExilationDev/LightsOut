using System;
using LightsOut.Scripts.Effects;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Entities;

public class Chest : Entity, IInteractable
{
    public event Action? IsInteracted;
    public bool IsOpen { get; private set; }
    public bool CanInteract => !IsOpen;
    public float InteractionRange => 32f;
    public bool IsHighlighted { get; set; }

    public InteractablePhysicsController interactablePhysicsController;

    public Chest(World world)
    {
        interactablePhysicsController = new InteractablePhysicsController(world, entityPosition, colliderOffsetPixels: new Vector2(0f, -2f));
        entityPosition = interactablePhysicsController.PixelPosition;
    }

    public override void LoadContent(ContentManager content, (EntityData entityData, AnimatedSprite animatedSprite) data)
    {
        entityData = data.entityData;
        animatedSprite = data.animatedSprite;
    }

    public override void Update(GameTime gameTime) { }

    public override void PostPhysicsUpdate(GameTime gameTime)
    {
        entityPosition = interactablePhysicsController.PixelPosition;
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        float entityFeetY = entityPosition.Y + animatedSprite.TextureRegion.Height;
        animatedSprite.Depth = DepthHelper.GetYSortDepth(entityFeetY);

        if (CanInteract) animatedSprite.SetAnimation(IsHighlighted ? "chest_highlight" : "chest_close");
        spriteBatch.Draw(animatedSprite, entityPosition);
    }

    public void Interact(Player player)
    {
        if (CanInteract) Open();
    }

    private void Open()
    {
        IsOpen = true;
        animatedSprite.SetAnimation("chest_open");
        IsInteracted?.Invoke();
    }

    public override EntityProgress GetProgress()
    {
        return base.GetProgress() with { Open = IsOpen };
    }

    public override void SetProgress(EntityProgress progress)
    {
        base.SetProgress(progress);
        if (progress.Open) Open();
    }
}