using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Graphics;
using MonoGameLibrary;

// References:
// [MGINPUT] MonoGame - Detecting a Key Press:
// https://docs.monogame.net/articles/getting_to_know/howto/input/HowTo_DetectKeyPress.html
// [MGSPRITESHEET] MonoGame.Extended - Spritesheet:
// https://www.monogameextended.net/docs/features/2d-animations/spritesheet/
// [MGANIMATEDSPRITE] MonoGame.Extended - AnimatedSprite:
// https://www.monogameextended.net/docs/features/2d-animations/animatedsprite/
// [MGANIM] MonoGame - Animating a Sprite:
// https://docs.monogame.net/articles/getting_to_know/howto/graphics/HowTo_Animate_Sprite.html
// [MGBATCH] MonoGame - SpriteBatch:
// https://docs.monogame.net/api/Microsoft.Xna.Framework.Graphics.SpriteBatch.html
// [CONTENT] MonoGame Community - Content.Load path:
// https://community.monogame.net/t/content-load-path/19828
// [C#] Microsoft coding conventions:
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions

namespace LightsOut.Scripts;

public class Player : Entity
{
    private readonly PlayerConfig config;
    private Vector2 inputMovement;
    private Vector2 prevMovement;

    // [C#] Expose the inherited world position to the camera without duplicating it.
    public Vector2 PlayerPosition { get => entityPosition; set => entityPosition = value; }

    public Player(PlayerConfig config) : base(config.Speed)
    {
        // [C#] Keep all player tunables in the injected configuration record.
        this.config = config;
    }

    public override void LoadContent(ContentManager content)
    {
        // [CONTENT][MGSPRITESHEET] Load the atlas asset through the MonoGame Content Pipeline.
        Texture2DAtlas atlas = content.Load<Texture2DAtlas>(config.AtlasPath);
        // [MGSPRITESHEET] SpriteSheet wraps the atlas and supplies named animation frames.
        spriteSheet = new SpriteSheet(config.SpriteSheetPath, atlas);
        DefineAnimations();

        // [C#] Initialize world position and facing from configured data.
        entityPosition = new Vector2(config.StartX, config.StartY);
        prevMovement = new Vector2(config.InitialFacingX, config.InitialFacingY);
    }

    public override void Update(GameTime gameTime)
    {
        // [MGINPUT] Convert keyboard state into movement and update the selected animation.
        CheckKeyboardInput();
        // [MGANIMATEDSPRITE] Advance the active animation using MonoGame's GameTime.
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        // [MGANIMATEDSPRITE][MGBATCH] Draw the current animation frame at the entity position.
        spriteBatch.Draw(animatedSprite, entityPosition, 0, Vector2.One);
    }

    private void DefineAnimations()
    {
        // [MGSPRITESHEET] Build each configured animation from the shared sprite sheet.
        foreach (KeyValuePair<string, PlayerAnimationConfig> animation in config.Animations)
        {
            PlayerAnimationConfig data = animation.Value;
            // [C#] Validate configuration at the content-loading boundary.
            if (data.FrameCount <= 0)
            {
                throw new InvalidDataException($"Animation {animation.Key} has no frames.");
            }

            spriteSheet.DefineAnimation(animation.Key, builder =>
            {
                // [MGSPRITESHEET] The builder controls looping and per-frame duration.
                builder.IsLooping(data.IsLooping);
                for (int i = 0; i < data.FrameCount; i++)
                {
                    // [C#] Frame timing comes from data; the first frame may pause differently.
                    float seconds = i == 0 ? data.FirstFrameSeconds : data.FrameSeconds;
                    // [MGSPRITESHEET] AddFrame maps a named atlas texture to a duration.
                    builder.AddFrame($"{data.FramePrefix}{i + 1:000}", TimeSpan.FromSeconds(seconds));
                }
            });
        }

        // [MGANIMATEDSPRITE] AnimatedSprite selects and plays one animation from the sheet.
        animatedSprite = new AnimatedSprite(spriteSheet, config.StartAnimation);
    }

    private void UpdateAnimation()
    {
        // [C#] Any nonzero input means the player is moving.
        bool isMoving = inputMovement.LengthSquared() > 0;
        // [C#] Keep the last facing direction when movement stops.
        Vector2 dir = isMoving ? inputMovement : prevMovement;

        // [MGANIM][MGBATCH] Flip the sprite horizontally when facing left.
        animatedSprite.Effect = dir.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        // Original naming convention: combine movement state with the configured facing names.
        string action = isMoving ? "walk" : "idle";
        string facing = dir.Y switch
        {
            > 0 => "back",
            < 0 => "front",
            _ => "side"
        };

        // [MGANIMATEDSPRITE] Switch clips only when the computed animation name changes.
        string nextAnimation = $"{action}_{facing}";
        if (currentAnimation != nextAnimation)
        {
            currentAnimation = nextAnimation;
            animatedSprite.SetAnimation(nextAnimation);
        }
    }

    private void CheckKeyboardInput()
    {
        // [C#] Remember the last nonzero direction so idle animation keeps facing correctly.
        if (inputMovement.LengthSquared() > 0)
        {
            prevMovement = inputMovement;
        }

        // [MGINPUT] Reference pattern: combine held keys into a 2D movement vector.
        // Original mapping: WASD and arrow keys feed the same horizontal/vertical axes.
        inputMovement = new Vector2(
            (Core.Input.Keyboard.IsKeyDown(Keys.A) || Core.Input.Keyboard.IsKeyDown(Keys.Left) ? -1 : 0) +
            (Core.Input.Keyboard.IsKeyDown(Keys.D) || Core.Input.Keyboard.IsKeyDown(Keys.Right) ? 1 : 0),
            (Core.Input.Keyboard.IsKeyDown(Keys.W) || Core.Input.Keyboard.IsKeyDown(Keys.Up) ? -1 : 0) +
            (Core.Input.Keyboard.IsKeyDown(Keys.S) || Core.Input.Keyboard.IsKeyDown(Keys.Down) ? 1 : 0));

        // [MGINPUT] Normalize diagonal input so movement speed stays consistent.
        entityPosition += NormalizeSafe(inputMovement) * entitySpeed;
        UpdateAnimation();
    }

    private static Vector2 NormalizeSafe(Vector2 value)
    {
        // [C#] Avoid normalizing a zero vector, which has no direction.
        if (value == Vector2.Zero)
        {
            return Vector2.Zero;
        }

        // [MGINPUT] Convert the direction to unit length before applying speed.
        value.Normalize();
        return value;
    }
}
