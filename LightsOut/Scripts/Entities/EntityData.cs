using System.Collections.Generic;

namespace LightsOut.Scripts.Entities;

public record FrameConfig(string Region, double Duration);
public record AnimationConfig(bool IsLooping, List<FrameConfig> Frames);
public record EntityData (
    string Name,
    string SpriteAtlas,
    int Health,
    float Damage,
    float Speed,
    AttackType AttackType,
    float TelegraphDuration,
    float AttackCooldown,
    float AttackRange,
    float AttackDamage,
    Dictionary<string, AnimationConfig> Animations
);

public enum AttackType
{
    Swing,
    Jump
}
