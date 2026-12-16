using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using LightsOut.MenuSupport;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts;

// settings from config/game.json, defaults are used if something is missing
public class GameConfig
{
    public WindowConfig Window { get; set; } = new WindowConfig();
    public SceneConfig Scene { get; set; } = new SceneConfig();
    public MenuConfig Menu { get; set; } = new MenuConfig();
    public GameplayConfig Gameplay { get; set; } = new GameplayConfig();
    public PlayerConfig Player { get; set; } = new PlayerConfig();

    // last load problem, empty if all good
    public static string LoadError { get; private set; } = "";

    public static GameConfig Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "config", "game.json");

        if (!File.Exists(path))
        {
            return UseDefaults("game.json not found: " + path);
        }

        try
        {
            return ReadFile(path);
        }
        catch (Exception error)
        {
            return UseDefaults("game.json could not be read, using defaults: " + error.Message);
        }
    }

    private static GameConfig ReadFile(string path)
    {
        JsonSerializerOptions options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        string json = File.ReadAllText(path);
        GameConfig config = JsonSerializer.Deserialize<GameConfig>(json, options);

        if (config == null)
        {
            return new GameConfig();
        }

        return config;
    }

    private static GameConfig UseDefaults(string problem)
    {
        LoadError = problem;
        Console.WriteLine("[GameConfig] " + LoadError);
        return new GameConfig();
    }

    // same as ParseColor but gives the fallback if it fails
    public static Color ParseColorOr(string text, Color fallback)
    {
        try
        {
            return ParseColor(text);
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    // "#RRGGBB" or "#RRGGBBAA" to Color
    public static Color ParseColor(string text)
    {
        string hex = CleanHex(text);
        uint value;
        bool isNumber = uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);

        if (hex.Length != 8 || !isNumber)
        {
            throw new FormatException("Invalid color value: " + text);
        }

        byte red = (byte)(value >> 24);
        byte green = (byte)(value >> 16);
        byte blue = (byte)(value >> 8);
        byte alpha = (byte)value;
        return new Color(red, green, blue, alpha);
    }

    // removes spaces and '#', adds full alpha if none was given
    private static string CleanHex(string text)
    {
        if (text == null)
        {
            return "";
        }

        string hex = text.Trim().TrimStart('#');

        if (hex.Length == 6)
        {
            hex += "FF";
        }

        return hex;
    }
}
