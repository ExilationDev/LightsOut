using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Graphics;
using MonoGameLibrary;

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
        CheckKeyboardInput();
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(animatedSprite, entityPosition, 0, Vector2.One);
    }

    private void DefineAnimations()
    {
        foreach (KeyValuePair<string, PlayerAnimationConfig> animation in config.Animations)
        {
            PlayerAnimationConfig data = animation.Value;
            if (data.FrameCount <= 0)
            {
                throw new InvalidDataException($"Animation {animation.Key} has no frames.");
            }

            spriteSheet.DefineAnimation(animation.Key, builder =>
            {
                builder.IsLooping(data.IsLooping);
                for (int i = 0; i < data.FrameCount; i++)
                {
                    float seconds = i == 0 ? data.FirstFrameSeconds : data.FrameSeconds;
                    builder.AddFrame($"{data.FramePrefix}{i + 1:000}", TimeSpan.FromSeconds(seconds));
                }
            });
        }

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

    private void CheckKeyboardInput()
    {
        if (inputMovement.LengthSquared() > 0)
        {
            prevMovement = inputMovement;
        }

        inputMovement = new Vector2(
            (Core.Input.Keyboard.IsKeyDown(Keys.A) || Core.Input.Keyboard.IsKeyDown(Keys.Left) ? -1 : 0) +
            (Core.Input.Keyboard.IsKeyDown(Keys.D) || Core.Input.Keyboard.IsKeyDown(Keys.Right) ? 1 : 0),
            (Core.Input.Keyboard.IsKeyDown(Keys.W) || Core.Input.Keyboard.IsKeyDown(Keys.Up) ? -1 : 0) +
            (Core.Input.Keyboard.IsKeyDown(Keys.S) || Core.Input.Keyboard.IsKeyDown(Keys.Down) ? 1 : 0));

        entityPosition += NormalizeSafe(inputMovement) * entitySpeed;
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
