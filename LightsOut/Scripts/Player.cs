using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Input;

namespace LightsOut.Scripts;

public class Player : Entity
{
    private readonly PlayerConfig config;
    private Vector2 inputMovement;
    private Vector2 prevMovement;

    public Vector2 PlayerPosition { get => entityPosition; set => entityPosition = value; }

    public Player(PlayerConfig config) : base(config.Speed)
    {
        this.config = config;
    }

    public override void LoadContent(ContentManager content)
    {
        Texture2DAtlas atlas = content.Load<Texture2DAtlas>(config.AtlasPath);
        spriteSheet = new SpriteSheet(config.SpriteSheetPath, atlas);
        DefineAnimations();

        entityPosition = new Vector2(config.StartX, config.StartY);
        prevMovement = new Vector2(config.InitialFacingX, config.InitialFacingY);
    }

    public override void Update(GameTime gameTime)
    {
        float elapsedSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        CheckKeyboardInput(elapsedSeconds);
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        Draw(spriteBatch, entityPosition);
    }

    public void Draw(SpriteBatch spriteBatch, Vector2 renderPosition)
    {
        spriteBatch.Draw(animatedSprite, renderPosition, 0, Vector2.One);
    }

    private void DefineAnimations()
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

        animatedSprite = new AnimatedSprite(spriteSheet, config.StartAnimation);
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

    private void CheckKeyboardInput(float elapsedSeconds)
    {
        var keyboardState = KeyboardExtended.GetState();

        if (inputMovement.LengthSquared() > 0)
        {
            prevMovement = inputMovement;
        }

        inputMovement = new Vector2(
            (keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.Left) ? -1 : 0) +
            (keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Right) ? 1 : 0),
            (keyboardState.IsKeyDown(Keys.W) || keyboardState.IsKeyDown(Keys.Up) ? -1 : 0) +
            (keyboardState.IsKeyDown(Keys.S) || keyboardState.IsKeyDown(Keys.Down) ? 1 : 0));

        entityPosition += NormalizeSafe(inputMovement) * entitySpeed * elapsedSeconds;
        UpdateAnimation();
    }

    private static Vector2 NormalizeSafe(Vector2 value)
    {
        if (value == Vector2.Zero)
        {
            return Vector2.Zero;
        }

        value.Normalize();
        return value;
    }
}
