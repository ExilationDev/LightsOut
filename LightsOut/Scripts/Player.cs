using System;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Input;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts;

public class Player : Entity
{
    private Vector2 inputMovement;
    private Vector2 prevMovement;

    public PlayerPhysicsController playerPhysicsController;

    public float PlayerSpeed { get => entitySpeed; }
    public Vector2 PlayerPosition { get => entityPosition; }
    public Vector2 InputMovement { get => inputMovement; }
    public Vector2 PreviousMovement { get => prevMovement; }
    public Vector2 PlayerVelocity { get => playerPhysicsController.PixelVelocity; }
    public string AnimationState { get => animatedSprite.CurrentAnimation; }

    public Player(World world) {
        playerPhysicsController = new PlayerPhysicsController(world, entityPosition, radius: 0.2f, colliderOffsetPixels: new Vector2(0f, -2f));
        entityPosition = playerPhysicsController.PixelPosition;
    }

    public override void LoadContent(ContentManager content)
    {
        Texture2DAtlas atlas = content.Load<Texture2DAtlas>("sprites/data/jessiee");
        spriteSheet = new SpriteSheet("sprites/player/jessiee_spritesheet", atlas);

        DefineAnimations(content, spriteSheet);

        prevMovement = new Vector2(0, 1);
    }

    public override void Update(GameTime gameTime)
    {
        CheckKeyboardInput();
    }

    public override void PostPhysicsUpdate(GameTime gameTime)
    {
        entityPosition = playerPhysicsController.PixelPosition;

        UpdateAnimation();
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(animatedSprite, entityPosition);
    }

    private void UpdateAnimation()
    {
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

    private void DefineAnimations(ContentManager content, SpriteSheet spriteSheet)
    {
        spriteSheet.DefineAnimation("idle_back", builder =>
        {
            builder.IsLooping(true)
            .AddFrame("jessiee_idle_back_001", TimeSpan.FromSeconds(0.4))
            .AddFrame("jessiee_idle_back_002", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_back_003", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_back_004", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_back_005", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_back_006", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_back_007", TimeSpan.FromSeconds(0.2));
        });

        spriteSheet.DefineAnimation("idle_side", builder =>
        {
            builder.IsLooping(true)
            .AddFrame("jessiee_idle_side_001", TimeSpan.FromSeconds(0.4))
            .AddFrame("jessiee_idle_side_002", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_side_003", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_side_004", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_side_005", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_side_006", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_side_007", TimeSpan.FromSeconds(0.2));
        });

        spriteSheet.DefineAnimation("idle_front", builder =>
        {
            builder.IsLooping(true)
            .AddFrame("jessiee_idle_front_001", TimeSpan.FromSeconds(0.4))
            .AddFrame("jessiee_idle_front_002", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_front_003", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_front_004", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_front_005", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_front_006", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_idle_front_007", TimeSpan.FromSeconds(0.2));
        });

        spriteSheet.DefineAnimation("walk_back", builder =>
        {
            builder.IsLooping(true)
            .AddFrame("jessiee_walk_back_001", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_back_002", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_back_003", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_back_004", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_back_005", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_back_006", TimeSpan.FromSeconds(0.2));
        });

        spriteSheet.DefineAnimation("walk_side", builder =>
        {
            builder.IsLooping(true)
            .AddFrame("jessiee_walk_side_001", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_side_002", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_side_003", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_side_004", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_side_005", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_side_006", TimeSpan.FromSeconds(0.2));
        });

        spriteSheet.DefineAnimation("walk_front", builder =>
        {
            builder.IsLooping(true)
            .AddFrame("jessiee_walk_front_001", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_front_002", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_front_003", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_front_004", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_front_005", TimeSpan.FromSeconds(0.2))
            .AddFrame("jessiee_walk_front_006", TimeSpan.FromSeconds(0.2));
        });

        animatedSprite = new AnimatedSprite(spriteSheet, "idle_back");
    }

    private void CheckKeyboardInput()
    {
        KeyboardStateExtended keyboardState = KeyboardExtended.GetState();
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

    Vector2 NormalizeSafe(Vector2 pos)
    {
        // this is to prevent NaN values
        if (pos == Vector2.Zero) return Vector2.Zero;
        pos.Normalize();
        return pos;
    }
}
