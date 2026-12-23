using System;
using System.Collections.Generic;
using LightsOut.Scripts.Effects;
using LightsOut.Scripts.Logic;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Animations;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Input;
using MonoGame.Extended.Timers;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Entities;

public class Player : Entity
{
    public event Action? Damaged;
    public event Action? Attacked;

    private readonly List<Entity> worldEntities;

    private KeyboardStateExtended keyboardState;
    private Vector2 inputMovement;
    private Vector2 prevMovement;

    private float hitFlashTimer;
    private float blinkTimer;
    private const float HitFlashDuration = 0.1f;
    private const float BlinkRateHz = 14f;
    private const float dashCooldown = 3f;
    private float dashTimer = dashCooldown;
    private float dashDuration = 0.2f;
    private bool canDash = true;
    private bool startDash = false;
    

    private AnimatedSprite slashSprite;
    private bool isSlashPlaying;
    private float slashAngle;
    private Vector2 slashDirection = Vector2.UnitX;
    private const float SlashOffsetPixels = 16f;

    public PlayerPhysicsController playerPhysicsController;
    public PlayerAttackController playerAttackController;

    public float MaxHealth
    {
        get { return entityMaxHealth; }
        set
        {
            entityMaxHealth = value;
        }
    }
    public float PlayerHealth
    {
        get { return entityHealth; }
        set
        {
            entityHealth = MathF.Max(value, 0);
        }
    }
    public bool IsDead { get { return PlayerHealth <= 0; } }
    public bool DeathAnimationFinished { get; private set; }
    public int PlayerLevel { get; set; }
    public float PlayerXP { get; set; }
    public float PlayerSpeed { get { return entitySpeed; } }
    public float PlayerDamage { get { return entityDamage; } set { entityDamage = value; } }
    public Vector2 PlayerPosition { get { return entityPosition; } }
    public Vector2 InputMovement { get { return inputMovement; } }
    public Vector2 PreviousMovement { get { return prevMovement; } }
    public Vector2 PlayerVelocity { get { return playerPhysicsController.PixelVelocity; } }
    public string AnimationState { get { return animatedSprite.CurrentAnimation; } }

    public Player(World world, List<Entity> entities)
    {
        worldEntities = entities;

        RebuildPhysics(world);
    }

    public override void LoadContent(ContentManager content, (EntityData entityData, AnimatedSprite animatedSprite) data)
    {
        entityMaxHealth = data.entityData.Health;
        entityHealth = data.entityData.Health;
        entitySpeed = data.entityData.Speed;
        entityDamage = data.entityData.AttackDamage;
        animatedSprite = data.animatedSprite;

        prevMovement = new Vector2(0, 1);
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            playerPhysicsController.Body.BodyType = BodyType.Static;
            return; // dead state
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // damaged indicator
        if (hitFlashTimer > 0f)
            hitFlashTimer = MathF.Max(0f, hitFlashTimer - dt);

        if (playerPhysicsController.IsInvulnerable)
            blinkTimer += dt;
        else
            blinkTimer = 0f;

        playerAttackController.Update(playerPhysicsController.ColliderCenterPixels, dt);

        keyboardState = KeyboardExtended.GetState();
        CheckKeyboardInput();

        IInteractable closestInteractable = null;
        float closestDistance = float.MaxValue;

        foreach (Entity entity in worldEntities)
        {
            if (entity is IInteractable interactable)
            {
                interactable.IsHighlighted = false;
                if (!interactable.CanInteract) continue;

                float distance = Vector2.DistanceSquared(PlayerPosition, entity.entityPosition);
                if (distance < interactable.InteractionRange * interactable.InteractionRange && distance < closestDistance)
                {
                    closestDistance = distance;
                    closestInteractable = interactable;
                }
            }
        }

        if (closestInteractable != null)
        {
            closestInteractable.IsHighlighted = true;
            if (keyboardState.WasKeyPressed(Keys.E))
            {
                closestInteractable.Interact(this);
            }
        }
        if (!canDash)
        {
            dashTimer -= dt;
            if (dashTimer < 0)
            {
                canDash = true;
                dashTimer = dashCooldown;
            }
        }
        if(startDash)
        {
            entitySpeed = 50f;
            dashDuration -= dt;
            if (dashDuration < 0)
            {
                entitySpeed = 10f;
                dashDuration = 0.2f;
                startDash = false;
            }
            
        }

    }
   
    public override void PostPhysicsUpdate(GameTime gameTime)
    {
        entityPosition = playerPhysicsController.PixelPosition;
        playerPhysicsController.Update(gameTime);
        playerAttackController.PostPhysicsUpdate();

        UpdateAnimation();
        animatedSprite.Update(gameTime);
        if (isSlashPlaying && slashSprite != null) slashSprite.Update(gameTime);
    }

    public override void SetProgress(EntityProgress progress)
    {
        base.SetProgress(progress);
        playerPhysicsController.Teleport(entityPosition / PixelsPerTile);
    }

    private void CheckKeyboardInput()
    {
        float speed = entitySpeed;

        if(keyboardState.WasKeyPressed(Keys.Space) && canDash)
        {
            startDash = true;
            canDash = false;
        }

        if (inputMovement.LengthSquared() > 0) prevMovement = inputMovement;
        inputMovement = new Vector2(
            (keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.Left) ? -1 : 0) +
            (keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Right) ? 1 : 0),
            (keyboardState.IsKeyDown(Keys.W) || keyboardState.IsKeyDown(Keys.Up) ? -1 : 0) +
            (keyboardState.IsKeyDown(Keys.S) || keyboardState.IsKeyDown(Keys.Down) ? 1 : 0)
        );

        // entityPosition += NormalizeSafe(inputMovement) * speed;
        playerPhysicsController.ApplyVelocity(NormalizeSafe(inputMovement), speed * 16);
    }

    static Vector2 NormalizeSafe(Vector2 pos)
    {
        // this is to prevent NaN values
        if (pos == Vector2.Zero) return Vector2.Zero;
        pos.Normalize();
        return pos;
    }

    private void OnDamaged(Fixture other)
    {
        if (IsDead) return;

        // damage
        Body? enemyBody = other.Body;
        if (enemyBody is null)
            return;

        Enemy? target = FindEnemyByBody(enemyBody);
        if (target is null)
            return;

        PlayerHealth -= target.entityDamage;
        hitFlashTimer = HitFlashDuration;
        blinkTimer = 0f;
        if (Damaged != null) Damaged();
    }

    public bool TryAttack(Vector2 worldPixels)
    {
        if (IsDead || !playerAttackController.TryAttack(playerPhysicsController.ColliderCenterPixels, worldPixels)) return false;

        slashAngle = playerAttackController.AimAngle;
        slashDirection = playerAttackController.AimDirection;

        if (slashSprite != null)
        {
            slashSprite.Effect = slashDirection.X < 0f
                ? SpriteEffects.FlipVertically
                : SpriteEffects.None;

            isSlashPlaying = true;
            slashSprite.SetAnimation("slash");
        }

        return true;
    }

    public void OnAttack(Fixture other, Vector2 attackDirection)
    {
        Body? enemyBody = other.Body;
        if (enemyBody is null)
            return;

        Enemy? target = FindEnemyByBody(enemyBody);
        if (target is null)
            return;

        target.TakeDamage(entityDamage);
        target.enemyPhysicsController.Push(attackDirection, 300f);
        if (Attacked != null) Attacked();
    }

    private Enemy? FindEnemyByBody(Body body)
    {
        for (int i = 0; i < worldEntities.Count; i++)
        {
            if (worldEntities[i] is Enemy enemy && enemy.enemyPhysicsController.Body == body)
                return enemy;
        }

        return null;
    }

    public void RebuildPhysics(World newWorld)
    {
        if (playerPhysicsController != null)
        {
            playerPhysicsController.EnemyDamagedPlayer -= OnDamaged;
            playerPhysicsController.Dispose();
        }

        if (playerAttackController != null)
        {
            playerAttackController.HitEnemy -= OnAttack;
            playerAttackController.Dispose();
        }

        playerPhysicsController = new PlayerPhysicsController(newWorld, Vector2.Zero);
        playerPhysicsController.EnemyDamagedPlayer += OnDamaged;

        playerAttackController = new PlayerAttackController(newWorld);
        playerAttackController.HitEnemy += OnAttack;

        hitFlashTimer = 0f;
        blinkTimer = 0f;

        isSlashPlaying = false;
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        float entityFeetY = entityPosition.Y + animatedSprite.TextureRegion.Height;
        animatedSprite.Depth = DepthHelper.GetYSortDepth(entityFeetY);
        animatedSprite.Color = GetDrawColor();
        spriteBatch.Draw(
            animatedSprite,
            entityPosition
        );

        DrawSlash(spriteBatch, animatedSprite.Depth);
    }

    private void UpdateAnimation()
    {
        if (IsDead)
        {
            if (animatedSprite.CurrentAnimation != "death") StartDeathAnimation();
            return;
        }
        bool isMoving = inputMovement.LengthSquared() > 0;
        Vector2 dir = isMoving ? inputMovement : prevMovement;

        animatedSprite.Effect = dir.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        string action = isMoving ? "walk" : "idle";
        string facing = "side";
        if (dir.Y > 0) facing = "back";
        if (dir.Y < 0) facing = "front";

        string nextAnimation = $"{action}_{facing}";
        if (currentAnimation != nextAnimation)
        {
            currentAnimation = nextAnimation;
            animatedSprite.SetAnimation(nextAnimation);
        }
    }

    // plays the death animation one time and waits for it to end
    private void StartDeathAnimation()
    {
        IAnimationController controller = animatedSprite.SetAnimation("death");
        controller.IsLooping = false;
        controller.OnAnimationEvent += OnDeathAnimationEvent;
    }

    private void OnDeathAnimationEvent(IAnimationController sender, AnimationEventTrigger trigger)
    {
        if (trigger == AnimationEventTrigger.AnimationCompleted) DeathAnimationFinished = true;
    }

    private Color GetDrawColor()
    {
        if (IsDead) return Color.White;

        if (hitFlashTimer > 0f) return Color.OrangeRed;

        if (playerPhysicsController.IsInvulnerable)
        {
            bool dim = ((int)MathF.Floor(blinkTimer * BlinkRateHz) % 2) == 0;
            return dim ? Color.White * 0.4f : Color.White;
        }

        return Color.White;
    }

    public void LoadSlashContent(AnimatedSprite animatedSprite)
    {
        slashSprite = animatedSprite;
    }

    public void DrawSlash(SpriteBatch spriteBatch, float slashLayerDepth)
    {
        if (!isSlashPlaying || slashSprite is null)
            return;

        Vector2 slashPos = playerPhysicsController.ColliderCenterPixels + slashDirection * SlashOffsetPixels;
        slashSprite.Depth = slashLayerDepth;
        spriteBatch.Draw(slashSprite, slashPos, slashAngle, Vector2.One);
    }
}