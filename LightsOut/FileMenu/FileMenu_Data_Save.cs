using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LightsOut.Scripts.Screens.File_menu;

public enum Difficulty { Easy, Normal, Hard }

// holds what the player picked, shared by everything
public static class GameSession
{
    public static int Seed { get; set; }
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public static string SaveName { get; set; } = "";
    public static float MusicVolume { get; set; } = 0.5f;
    public static float SfxVolume { get; set; } = 1f;

    // on/off switches from the Settings page
    public static bool SfxEnabled { get; set; } = true;
    public static bool MusicEnabled { get; set; } = true;
    public static bool VfxEnabled { get; set; } = true;

    // writes the current save file again (same name, seed and difficulty)
    public static void SaveNow()
    {
        if (SaveName != "") SaveStorage.Save(SaveName, Seed, Difficulty);
    }
}

public record SaveData(string Name, int Seed, Difficulty Difficulty);

// what the save picker shows under the list
public record SaveInfo(int Seed, Difficulty Difficulty, DateTime Saved);

// saves are json files in %AppData%\LightsOut\Saves\<name>.json
public static class SaveStorage
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LightsOut", "Saves");

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // what goes inside the file (name is the file name)
    private class SaveFile
    {
        public int Seed { get; set; }
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;
    }

    private static string FilePath(string name) => Path.Combine(Root, name + ".json");

    // list of save names, newest first
    public static string[] ListSaves()
    {
        Try(() => Directory.CreateDirectory(Root));
        if (!Directory.Exists(Root)) return Array.Empty<string>();

        return Directory.GetFiles(Root, "*.json")
            .OrderByDescending(File.GetLastWriteTime)
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();
    }

    // makes a new save, adds a number if the name is taken
    public static SaveData Create(string name, int seed, Difficulty difficulty)
    {
        Try(() => Directory.CreateDirectory(Root));
        string free = FreeName(name, "Save", n => File.Exists(FilePath(n)));

        var file = new SaveFile { Seed = seed, Difficulty = difficulty };
        Try(() => File.WriteAllText(FilePath(free), JsonSerializer.Serialize(file, Json)));
        return new SaveData(free, seed, difficulty);
    }

    // reads a save, defaults if the file is bad
    public static SaveData Load(string name)
    {
        SaveFile file = new SaveFile();
        Try(() => file = JsonSerializer.Deserialize<SaveFile>(File.ReadAllText(FilePath(name)), Json) ?? file);
        return new SaveData(name, file.Seed, file.Difficulty);
    }

    // details for the save picker: seed, difficulty and when the file was saved
    public static SaveInfo GetInfo(string name)
    {
        SaveData data = Load(name);
        return new SaveInfo(data.Seed, data.Difficulty, File.GetLastWriteTime(FilePath(name)));
    }

    // writes a save again (same name), used by Save in the pause menu. Updates the "Saved" time
    public static void Save(string name, int seed, Difficulty difficulty)
    {
        Try(() => Directory.CreateDirectory(Root));
        var file = new SaveFile { Seed = seed, Difficulty = difficulty };
        Try(() => File.WriteAllText(FilePath(name), JsonSerializer.Serialize(file, Json)));
    }

    public static void Delete(string name) => Try(() => File.Delete(FilePath(name)));

    // file errors just return false, no crash
    private static bool Try(Action action)
    {
        try { action(); return true; }
        catch (Exception) { return false; }
    }

    // taken names become Name2, Name3...
    private static string FreeName(string name, string fallback, Func<string, bool> taken)
    {
        string baseName = name.Trim().Length > 0 ? name.Trim() : fallback;
        string result = baseName;
        for (int number = 2; taken(result); number++) result = baseName + number;
        return result;
    }
}