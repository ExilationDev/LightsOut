using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace LightsOut.Scripts.Screens.File_menu;

public enum Difficulty { Easy, Normal, Hard }

// What the player chose in the file menu, so the game can read it afterwards.
public static class GameSession
{
    public static int Seed { get; set; }
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public static string DatabaseName { get; set; } = "";
    public static string SaveName { get; set; } = "";
    public static float MusicVolume { get; set; } = 0.5f; // 0 to 1 (from Options)
    public static float SfxVolume { get; set; } = 1f;
}

public record SaveData(string Name, int Seed, Difficulty Difficulty);

// Reads and writes the save files.
//   a "database" = a folder in %AppData%\LightsOut\Saves
//   a "save"     = a .sav file inside that folder
public static class SaveStorage
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LightsOut", "Saves");

    private static string Folder(string database) => Path.Combine(Root, database);
    private static string FilePath(string database, string name) => Path.Combine(Folder(database), name + ".sav");

    // All databases (folders).
    public static string[] ListDatabases()
    {
        Try(() => Directory.CreateDirectory(Root));
        return Directory.GetDirectories(Root).Select(Path.GetFileName).OrderBy(n => n).ToArray();
    }

    // Makes a new database. Returns its name, or null if it failed.
    public static string CreateDatabase(string name)
    {
        string free = FreeName(name, "Data", n => Directory.Exists(Folder(n)));
        return Try(() => Directory.CreateDirectory(Folder(free))) ? free : null;
    }

    // A database is fine if it is empty or only has .sav files.
    public static bool IsValidDatabase(string database) =>
        Directory.Exists(Folder(database)) && Directory.EnumerateFileSystemEntries(Folder(database))
            .All(p => p.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) && File.Exists(p));

    // Deletes a whole database (the folder and all its saves). If it has other files inside, it is not deleted.
    public static bool DeleteDatabase(string database) =>
        IsValidDatabase(database) && Try(() => Directory.Delete(Folder(database), true));

    // All saves of a database. Newest first.
    public static string[] ListSaves(string database) =>
        !Directory.Exists(Folder(database)) ? Array.Empty<string>() :
        Directory.GetFiles(Folder(database), "*.sav")
            .OrderByDescending(File.GetLastWriteTime)
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();

    // Makes a new save file.
    public static SaveData Create(string database, string name, int seed, Difficulty difficulty)
    {
        string free = FreeName(name, "Save", n => File.Exists(FilePath(database, n)));
        Try(() => File.WriteAllLines(FilePath(database, free), new[] { "seed=" + seed, "difficulty=" + difficulty }));
        return new SaveData(free, seed, difficulty);
    }

    // Reads a save file.
    public static SaveData Load(string database, string name)
    {
        var values = new Dictionary<string, string>();
        Try(() =>
        {
            // Every line looks like "name=value"
            foreach (string[] pair in File.ReadAllLines(FilePath(database, name)).Select(line => line.Split('=', 2)))
                if (pair.Length == 2) values[pair[0]] = pair[1];
        });

        int.TryParse(values.GetValueOrDefault("seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed);
        if (!Enum.TryParse(values.GetValueOrDefault("difficulty"), out Difficulty difficulty))
            difficulty = Difficulty.Normal; // no difficulty saved = Normal

        return new SaveData(name, seed, difficulty);
    }

    public static void Delete(string database, string name) => Try(() => File.Delete(FilePath(database, name)));

    // Runs a file action. If it fails it only returns false, so the game does not crash.
    private static bool Try(Action action)
    {
        try { action(); return true; }
        catch (Exception) { return false; }
    }

    // If the name is taken it becomes Name2, Name3, ...
    private static string FreeName(string name, string fallback, Func<string, bool> taken)
    {
        string baseName = name.Trim().Length > 0 ? name.Trim() : fallback;
        string result = baseName;
        for (int number = 2; taken(result); number++) result = baseName + number;
        return result;
    }
}