using System;
using LightsOut.Scripts.Effects;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Entities;

public class Portal: Entity, IInteractable
{
    public bool IsOpen { get; private set; }
    public bool CanInteract => !IsOpen;
    public float InteractionRange => 32f;
    public bool IsHighlighted { get; set; }

    public InteractablePhysicsController interactablePhysicsController;
    public event Action OnPortalActivated;

    public Portal(World world)
    {
        interactablePhysicsController = new InteractablePhysicsController(world, entityPosition, colliderOffsetPixels: new Vector2(0f, -10f));
        entityPosition = interactablePhysicsController.PixelPosition;
    }

    public override void LoadContent(ContentManager content, (EntityData entityData, AnimatedSprite animatedSprite) data)
    {
        entityData = data.entityData;
        animatedSprite = data.animatedSprite;
    }

    public override void Update(GameTime gameTime)
    {
        if (CanInteract) animatedSprite.SetAnimation(IsHighlighted ? "door_highlight" : "door_idle");
    }

    public override void PostPhysicsUpdate(GameTime gameTime)
    {
        entityPosition = interactablePhysicsController.PixelPosition;
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        float entityFeetY = entityPosition.Y + animatedSprite.TextureRegion.Height / 2.5f;
        animatedSprite.Depth = DepthHelper.GetYSortDepth(entityFeetY);

        spriteBatch.Draw(animatedSprite, entityPosition);
    }

    public void Interact(Player player)
    {
        if (!CanInteract) return;
        IsOpen = true;
        animatedSprite.SetAnimation("door_open");
        OnPortalActivated?.Invoke();
    }
}

