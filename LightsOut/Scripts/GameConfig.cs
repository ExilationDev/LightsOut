using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts;

public sealed class GameConfig
{
    public required WindowConfig Window { get; init; }
    public required SceneConfig Scene { get; init; }
    public required MenuConfig Menu { get; init; }
    public required GameplayConfig Gameplay { get; init; }
    public required PlayerConfig Player { get; init; }

    public static GameConfig Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "config", "game.json");
        JsonSerializerOptions options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        return JsonSerializer.Deserialize<GameConfig>(File.ReadAllText(path), options)
            ?? throw new InvalidDataException($"Could not load game config: {path}");
    }

    public static Color ParseColor(string value)
    {
        string hex = value.Trim().TrimStart('#');
        if (hex.Length == 6)
        {
            hex += "FF";
        }

        if (hex.Length != 8 ||
            !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgba))
        {
            throw new FormatException($"Invalid color value: {value}");
        }

        return new Color(
            (byte)(rgba >> 24),
            (byte)(rgba >> 16),
            (byte)(rgba >> 8),
            (byte)rgba);
    }
}

public sealed record WindowConfig
{
    public required string Title { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required bool FullScreen { get; init; }
    public required bool Borderless { get; init; }
    public required bool AllowUserResizing { get; init; }
}

public sealed record SceneConfig
{
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required string ClearColor { get; init; }
}

public sealed record MenuConfig
{
    public required string BackgroundPath { get; init; }
    public required float BackgroundFrameSeconds { get; init; }
    public required string Title { get; init; }
    public required int TitleScale { get; init; }
    public required int TitleY { get; init; }
    public required int ButtonWidth { get; init; }
    public required int ButtonHeight { get; init; }
    public required float VisualScale { get; init; }
    public required int IconSlotWidth { get; init; }
    public required int IconInset { get; init; }
    public required int IconTextGap { get; init; }
    public required int IconVerticalPadding { get; init; }
    public required int LabelVerticalNudge { get; init; }
    public required int LabelShadowOffset { get; init; }
    public required float HoverSpeed { get; init; }
    public required float HoverLetterDelay { get; init; }
    public required float HoverAmplitude { get; init; }
    public required float IconGlowOpacity { get; init; }
    public required string TextColor { get; init; }
    public required string ShadowColor { get; init; }
    public required string IconGlowColor { get; init; }
    public required List<MenuButtonConfig> Buttons { get; init; }
}

public sealed record MenuButtonConfig
{
    public required string Label { get; init; }
    public required int X { get; init; }
    public required int Y { get; init; }
    public required string IconPath { get; init; }
    public required MenuAction Action { get; init; }
    // [C#] Optional flag with default value for data-driven sign-plate button layout.
    public bool TextOnIcon { get; init; } = false;
}

public enum MenuAction
{
    None,
    Play,
    Quit
}

public sealed record GameplayConfig
{
    public required int ViewWidth { get; init; }
    public required int ViewHeight { get; init; }
    public required float CameraSmoothing { get; init; }
    public required string ClearColor { get; init; }
    public int WorldSeed { get; init; }
}

public sealed record PlayerConfig
{
    public required float SpeedPixelsPerSecond { get; init; }
    public required string AtlasPath { get; init; }
    public required string SpriteSheetPath { get; init; }
    public required string StartAnimation { get; init; }
    public required float StartX { get; init; }
    public required float StartY { get; init; }
    public required float InitialFacingX { get; init; }
    public required float InitialFacingY { get; init; }
    public required Dictionary<string, PlayerAnimationConfig> Animations { get; init; }
}

public sealed record PlayerAnimationConfig
{
    public required string FramePrefix { get; init; }
    public required int FrameCount { get; init; }
    public required bool IsLooping { get; init; }
    public required float FirstFrameSeconds { get; init; }
    public required float FrameSeconds { get; init; }
}
