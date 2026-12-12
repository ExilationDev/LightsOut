using System.Collections.Generic;

namespace LightsOut.Scripts.Entities;

public record FrameConfig(string Region, double Duration);
public record AnimationConfig(bool IsLooping, List<FrameConfig> Frames);
public record EntityData (
    string Name,
    string SpriteAtlas,
    int Health,
    float Speed,
    Dictionary<string, AnimationConfig> Animations
);
