using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using MonoGame.Extended.Graphics;

namespace LightsOut.Scripts.Entities;

public class EntityDataManager
{
    private readonly ContentManager _content;
    private readonly Dictionary<string, SpriteSheet> _spriteSheetCache = new();

    public EntityDataManager(ContentManager content)
    {
        _content = content;
    }

    public (EntityData Config, AnimatedSprite Sprite) CreateEntityVisuals(string configPath, string defaultAnimation = "idle")
    {
        EntityData config = _content.Load<EntityData>(configPath);

        if (!_spriteSheetCache.TryGetValue(config.Name, out SpriteSheet spriteSheet))
        {
            Texture2DAtlas atlas = _content.Load<Texture2DAtlas>(config.SpriteAtlas);
            spriteSheet = new SpriteSheet($"SpriteSheet/{config.Name}", atlas);

            foreach (var (animName, animConfig) in config.Animations)
            {
                spriteSheet.DefineAnimation(animName, builder =>
                {
                    builder.IsLooping(animConfig.IsLooping);
                    foreach (var frame in animConfig.Frames)
                    {
                        builder.AddFrame(frame.Region, TimeSpan.FromSeconds(frame.Duration));
                    }
                });
            }

            _spriteSheetCache[config.Name] = spriteSheet;
        }

        AnimatedSprite animatedSprite = new AnimatedSprite(spriteSheet, defaultAnimation);
        return (config, animatedSprite);
    }
}
