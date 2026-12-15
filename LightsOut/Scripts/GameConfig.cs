using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts;

// settings from config/game.json, defaults if something is missing
public class GameConfig
{
    public WindowConfig Window { get; set; } = new WindowConfig();
    public SceneConfig Scene { get; set; } = new SceneConfig();
    public MenuConfig Menu { get; set; } = new MenuConfig();
    public GameplayConfig Gameplay { get; set; } = new GameplayConfig();
    public PlayerConfig Player { get; set; } = new PlayerConfig();

    // last load problem, empty if all good
    public static string LoadError { get; private set; } = "";

    // reads the json, falls back to defaults if missing or broken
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
        Console.WriteLine("[GameConfig] " + LoadError);
    }

    // same as ParseColor but gives the fallback if it fails
    public static Color ParseColorOr(string text, Color fallback)
    {
        try { return ParseColor(text); }
        catch (Exception) { return fallback; }
    }

    // "#RRGGBB" or "#RRGGBBAA" to Color
    public static Color ParseColor(string text)
    {
        string hex = (text ?? "").Trim().TrimStart('#');
        if (hex.Length == 6) hex += "FF"; // no alpha given = fully visible

        if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
            throw new FormatException("Invalid color value: " + text);

        byte red = (byte)(value >> 24);
        byte green = (byte)(value >> 16);
        byte blue = (byte)(value >> 8);
        byte alpha = (byte)value;
        return new Color(red, green, blue, alpha);
    }
}