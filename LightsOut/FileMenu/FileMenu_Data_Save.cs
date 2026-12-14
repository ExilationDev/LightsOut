using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace LightsOut.Scripts.Screens.File_menu;

public enum Difficulty { Easy, Normal, Hard }

// What the player picked in the file menu
public static class GameSession
{
    public static int Seed { get; set; }
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public static string DatabaseName { get; set; } = "";
    public static string SaveName { get; set; } = "";
    public static float MusicVolume { get; set; } = 0.5f;
    public static float SfxVolume { get; set; } = 1f;
}

public record SaveData(string Name, int Seed, Difficulty Difficulty);

// Database = folder in %AppData%\LightsOut\Saves, save = .sav file inside it
public static class SaveStorage
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LightsOut", "Saves");

    private static string Folder(string database) => Path.Combine(Root, database);
    private static string FilePath(string database, string name) => Path.Combine(Folder(database), name + ".sav");

    public static string[] ListDatabases()
    {
        Try(() => Directory.CreateDirectory(Root));
        return Directory.GetDirectories(Root).Select(Path.GetFileName).OrderBy(n => n).ToArray();
    }

    // Returns the final name, or null if it failed
    public static string CreateDatabase(string name)
    {
        string free = FreeName(name, "Data", n => Directory.Exists(Folder(n)));
        return Try(() => Directory.CreateDirectory(Folder(free))) ? free : null;
    }

    // Valid = empty or only .sav files
    public static bool IsValidDatabase(string database) =>
        Directory.Exists(Folder(database)) && Directory.EnumerateFileSystemEntries(Folder(database))
            .All(p => p.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) && File.Exists(p));

    public static bool DeleteDatabase(string database) =>
        IsValidDatabase(database) && Try(() => Directory.Delete(Folder(database), true));

    // Newest first
    public static string[] ListSaves(string database) =>
        !Directory.Exists(Folder(database)) ? Array.Empty<string>() :
        Directory.GetFiles(Folder(database), "*.sav")
            .OrderByDescending(File.GetLastWriteTime)
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();

    public static SaveData Create(string database, string name, int seed, Difficulty difficulty)
    {
        string free = FreeName(name, "Save", n => File.Exists(FilePath(database, n)));
        Try(() => File.WriteAllLines(FilePath(database, free), new[] { "seed=" + seed, "difficulty=" + difficulty }));
        return new SaveData(free, seed, difficulty);
    }

    public static SaveData Load(string database, string name)
    {
        var values = new Dictionary<string, string>();
        Try(() =>
        {
            // lines look like "name=value"
            foreach (string[] pair in File.ReadAllLines(FilePath(database, name)).Select(line => line.Split('=', 2)))
                if (pair.Length == 2) values[pair[0]] = pair[1];
        });

        int.TryParse(values.GetValueOrDefault("seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed);
        if (!Enum.TryParse(values.GetValueOrDefault("difficulty"), out Difficulty difficulty))
            difficulty = Difficulty.Normal;

        return new SaveData(name, seed, difficulty);
    }

    public static void Delete(string database, string name) => Try(() => File.Delete(FilePath(database, name)));

    // File errors only return false, they never crash the game
    private static bool Try(Action action)
    {
        try { action(); return true; }
        catch (Exception) { return false; }
    }

    // Taken names become Name2, Name3...
    private static string FreeName(string name, string fallback, Func<string, bool> taken)
    {
        string baseName = name.Trim().Length > 0 ? name.Trim() : fallback;
        string result = baseName;
        for (int number = 2; taken(result); number++) result = baseName + number;
        return result;
    }
}