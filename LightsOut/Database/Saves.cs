using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace LightsOut.Scripts.Screens.File_menu;

public enum Difficulty { Easy, Normal, Hard }

/// <summary>What the player picked in the menu. The game reads this after "Apply".</summary>
public static class GameSession
{
    public static int Seed { get; set; }
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public static int DatabaseSlot { get; set; }
    public static string DatabaseName { get; set; } = "";
    public static string SaveName { get; set; } = "";
    public static float MusicVolume { get; set; } = 0.5f; // 0 to 1
    public static float SfxVolume { get; set; } = 1f;     // 0 to 1
    public static bool VfxEnabled { get; set; } = true;

    /// <summary>Pushes the current volume settings to MonoGame.</summary>
    public static void ApplyVolume()
    {
        MediaPlayer.Volume = MusicVolume;
        SoundEffect.MasterVolume = SfxVolume;
    }
}

public record SaveData(string Name, int Seed, Difficulty Difficulty);

/// <summary>
/// A "database" is a folder in %AppData%\LightsOut\Saves.
/// A "save" is a .sav text file inside that folder (one "key=value" per line).
/// Every method catches IO errors, so a bad disk or locked file never crashes the menu.
/// </summary>
public static class SaveStorage
{
    private const string SaveExtension = ".sav";
    private const int MaxNameLength = 24;

    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LightsOut", "Saves");

    // Windows does not allow these as file or folder names.
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "LPT1", "LPT2", "LPT3"
    };

    private static string DatabasePath(string database) => Path.Combine(Root, database);
    private static string SavePath(string database, string name) => Path.Combine(DatabasePath(database), name + SaveExtension);

    // ------------------------------------------------------------------ databases

    /// <summary>All databases (folders), sorted by name.</summary>
    public static string[] ListDatabases()
    {
        try
        {
            Directory.CreateDirectory(Root);
            return Directory.GetDirectories(Root)
                .Select(folder => Path.GetFileName(folder))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>Creates a database. Returns its final name, or null if it could not be created.</summary>
    public static string CreateDatabase(string name)
    {
        string free = FreeName(name, "Data", candidate => Directory.Exists(DatabasePath(candidate)));
        return TryRun(() => Directory.CreateDirectory(DatabasePath(free))) ? free : null;
    }

    /// <summary>A database is valid when it exists and contains nothing but .sav files.</summary>
    public static bool IsValidDatabase(string database)
    {
        if (string.IsNullOrEmpty(database) || !Directory.Exists(DatabasePath(database))) return false;

        try
        {
            return Directory.EnumerateFileSystemEntries(DatabasePath(database))
                .All(path => path.EndsWith(SaveExtension, StringComparison.OrdinalIgnoreCase) && File.Exists(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Deletes a database and its saves. Refuses if it holds anything that is not a .sav file.</summary>
    public static bool DeleteDatabase(string database) =>
        IsValidDatabase(database) && TryRun(() => Directory.Delete(DatabasePath(database), true));

    // ------------------------------------------------------------------ saves

    /// <summary>All saves of a database, newest first.</summary>
    public static string[] ListSaves(string database)
    {
        if (string.IsNullOrEmpty(database) || !Directory.Exists(DatabasePath(database))) return Array.Empty<string>();

        try
        {
            return Directory.GetFiles(DatabasePath(database), "*" + SaveExtension)
                .OrderByDescending(path => File.GetLastWriteTime(path))
                .Select(path => Path.GetFileNameWithoutExtension(path))
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>Creates a save file. Returns null if it could not be written.</summary>
    public static SaveData Create(string database, string name, int seed, Difficulty difficulty)
    {
        string free = FreeName(name, "Save", candidate => File.Exists(SavePath(database, candidate)));
        string[] lines =
        {
            "seed=" + seed.ToString(CultureInfo.InvariantCulture),
            "difficulty=" + difficulty
        };

        return TryRun(() => File.WriteAllLines(SavePath(database, free), lines))
            ? new SaveData(free, seed, difficulty)
            : null;
    }

    /// <summary>Reads a save file. Returns null if it cannot be read.</summary>
    public static SaveData Load(string database, string name)
    {
        string[] lines = null;
        if (!TryRun(() => lines = File.ReadAllLines(SavePath(database, name)))) return null;

        var values = new Dictionary<string, string>();
        foreach (string line in lines)
        {
            string[] pair = line.Split('=', 2); // "key=value"
            if (pair.Length == 2) values[pair[0].Trim()] = pair[1].Trim();
        }

        int.TryParse(values.GetValueOrDefault("seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed);

        if (!Enum.TryParse(values.GetValueOrDefault("difficulty"), out Difficulty difficulty)
            || !Enum.IsDefined(typeof(Difficulty), difficulty))
        {
            difficulty = Difficulty.Normal; // missing or unknown value
        }

        return new SaveData(name, seed, difficulty);
    }

    public static void Delete(string database, string name) =>
        TryRun(() => File.Delete(SavePath(database, name)));

    // ------------------------------------------------------------------ helpers

    /// <summary>Runs a file action. Returns false instead of throwing when it fails.</summary>
    private static bool TryRun(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Makes a safe file name, then adds 2, 3, ... until nothing uses it yet.</summary>
    private static string FreeName(string name, string fallback, Func<string, bool> isTaken)
    {
        string clean = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
        if (clean.Length > MaxNameLength) clean = clean[..MaxNameLength];
        if (clean.Length == 0) clean = fallback;
        if (ReservedNames.Contains(clean)) clean = "_" + clean;

        string result = clean;
        for (int number = 2; isTaken(result); number++) result = clean + number;
        return result;
    }
}