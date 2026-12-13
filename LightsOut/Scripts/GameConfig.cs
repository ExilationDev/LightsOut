using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts;

// Settings loaded from config/game.json. Missing values use defaults.
public class GameConfig
{
    public WindowConfig Window { get; set; } = new WindowConfig();
    public SceneConfig Scene { get; set; } = new SceneConfig();
    public MenuConfig Menu { get; set; } = new MenuConfig();
    public GameplayConfig Gameplay { get; set; } = new GameplayConfig();
    public PlayerConfig Player { get; set; } = new PlayerConfig();

    // What went wrong while loading (empty = fine)
    public static string LoadError { get; private set; } = "";

    // Falls back to defaults if the file is missing or broken
    public static GameConfig Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "config", "game.json");
        if (!File.Exists(path))
        {
            LoadError = "game.json not found: " + path;
            Report();
            return new GameConfig();
        }

        JsonSerializerOptions options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        try
        {
            return JsonSerializer.Deserialize<GameConfig>(File.ReadAllText(path), options) ?? new GameConfig();
        }
        catch (Exception error)
        {
            LoadError = "game.json could not be read, using defaults: " + error.Message;
            Report();
            return new GameConfig();
        }
    }

    private static void Report()
    {
        System.Diagnostics.Debug.WriteLine("[GameConfig] " + LoadError);
        Console.WriteLine("[GameConfig] " + LoadError);
    }

    // Like ParseColor, but returns the fallback on a bad value
    public static Color ParseColorOr(string text, Color fallback)
    {
        try { return ParseColor(text); }
        catch (Exception) { return fallback; }
    }

    // "#RRGGBB" or "#RRGGBBAA" -> Color
    public static Color ParseColor(string text)
    {
        string hex = (text ?? "").Trim().TrimStart('#');
        if (hex.Length == 6) hex += "FF";

        if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
            throw new FormatException("Invalid color value: " + text);

        byte red = (byte)(value >> 24);
        byte green = (byte)(value >> 16);
        byte blue = (byte)(value >> 8);
        byte alpha = (byte)value;
        return new Color(red, green, blue, alpha);
    }
}