using System;
using System.Collections.Generic;
using LightsOut.Scripts.Effects;
using LightsOut.Scripts.Logic;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Input;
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

    private AnimatedSprite slashSprite;
    private bool isSlashPlaying;
    private float slashAngle;
    private Vector2 slashDirection = Vector2.UnitX;
    private const float SlashOffsetPixels = 16f;

    public PlayerPhysicsController playerPhysicsController;
    public PlayerAttackController playerAttackController;

    public float MaxHealth
    {
        get => entityMaxHealth;
        set
        {
            entityMaxHealth = value;
        }
    }
    public float PlayerHealth {
        get => entityHealth;
        set {
            entityHealth = MathF.Max(value, 0);
        }
    }
    public bool IsDead => PlayerHealth <= 0;
    public int PlayerLevel { get; set; }
    public float PlayerXP { get; set; }
    public float PlayerSpeed { get => entitySpeed; }
    public float PlayerDamage { get => entityDamage; set => entityDamage = value; }
    public Vector2 PlayerPosition { get => entityPosition; }
    public Vector2 InputMovement { get => inputMovement; }
    public Vector2 PreviousMovement { get => prevMovement; }
    public Vector2 PlayerVelocity { get => playerPhysicsController.PixelVelocity; }
    public string AnimationState { get => animatedSprite.CurrentAnimation; }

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
    public override void SetProgress(EntityProgress progress)
    {
        base.SetProgress(progress);
        playerPhysicsController.Teleport(entityPosition / PixelsPerTile);
    }

<<<<<<< Updated upstream
=======
    private void CheckKeyboardInput()
    {
        float speed = entitySpeed;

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

>>>>>>> Stashed changes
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

    private void UpdateAnimation()
    {
        if (IsDead)
        {
            if (animatedSprite.CurrentAnimation != "death") animatedSprite.SetAnimation("death");
            return;
        }
        bool isMoving = inputMovement.LengthSquared() > 0;
        Vector2 dir = isMoving ? inputMovement : prevMovement;

        animatedSprite.Effect = dir.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        string action = isMoving ? "walk" : "idle";
        string facing = dir.Y switch
        {
            > 0 => "back",
            < 0 => "front",
            _ => "side"
        };

        string nextAnimation = $"{action}_{facing}";
        if (currentAnimation != nextAnimation)
        {
            currentAnimation = nextAnimation;
            animatedSprite.SetAnimation(nextAnimation);
        }
    }

    private void CheckKeyboardInput()
    {
        float speed = entitySpeed;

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

    private void OnDamaged(Fixture other)
    {
        // damage
        if (other.Body?.Tag is EntityData data)
        {
            PlayerHealth -= data.AttackDamage;
            System.Diagnostics.Debug.WriteLine(entityHealth);
            hitFlashTimer = HitFlashDuration;
            blinkTimer = 0f;
            Damaged?.Invoke();
        }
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
        }

        slashSprite.SetAnimation("slash");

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
        Attacked?.Invoke();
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

    static Vector2 NormalizeSafe(Vector2 pos)
    {
        // this is to prevent NaN values
        if (pos == Vector2.Zero) return Vector2.Zero;
        pos.Normalize();
        return pos;
    }
}