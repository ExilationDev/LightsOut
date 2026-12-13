using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts;

/// <summary>
/// All the game settings, loaded from config/game.json (next to the .exe).
/// Each part (window, scene, menu...) is its own small class in ConfigSections.cs.
/// Every value has a default, so a missing line in the JSON never crashes the game.
/// </summary>
public class GameConfig
{
    public WindowConfig Window { get; set; } = new WindowConfig();
    public SceneConfig Scene { get; set; } = new SceneConfig();
    public MenuConfig Menu { get; set; } = new MenuConfig();
    public GameplayConfig Gameplay { get; set; } = new GameplayConfig();
    public PlayerConfig Player { get; set; } = new PlayerConfig();

    /// <summary>What went wrong while loading game.json (empty = nothing). Shown in the Output window.</summary>
    public static string LoadError { get; private set; } = "";

    /// <summary>
    /// Reads config/game.json. If the file is missing or has a mistake, the defaults are used
    /// and the reason is saved in LoadError (the game still starts).
    /// </summary>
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
            PropertyNameCaseInsensitive = true,             // "fullScreen" and "FullScreen" both work
            ReadCommentHandling = JsonCommentHandling.Skip, // // comments are allowed in the file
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
        System.Diagnostics.Debug.WriteLine("[GameConfig] " + LoadError); // Visual Studio: Output window
        Console.WriteLine("[GameConfig] " + LoadError);
    }

    /// <summary>Like ParseColor, but returns 'fallback' instead of crashing when the text is not a color.</summary>
    public static Color ParseColorOr(string text, Color fallback)
    {
        try { return ParseColor(text); }
        catch (Exception) { return fallback; }
    }

    /// <summary>Turns "#RRGGBB" or "#RRGGBBAA" into a Color. The # is optional.</summary>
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