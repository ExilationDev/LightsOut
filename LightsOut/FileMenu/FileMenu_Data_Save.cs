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
    private const float StartMusicVolume = 0.5f;
    private const float StartSfxVolume = 1f;

    public static int Seed { get; set; }
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public static string SaveName { get; set; } = "";
    public static float MusicVolume { get; set; } = StartMusicVolume;
    public static float SfxVolume { get; set; } = StartSfxVolume;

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
    public const string DefaultName = "Save";

    private const string GameFolder = "LightsOut";
    private const string SavesFolder = "Saves";
    private const string FileExtension = ".json";
    private const string SearchPattern = "*" + FileExtension;
    private const int FirstDuplicateNumber = 2; // taken names become Name2, Name3...

    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), GameFolder, SavesFolder);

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

    // ------------------------------------------------------------ public
    // list of save names, newest first
    public static string[] ListSaves()
    {
        CreateFolder();
        if (!Directory.Exists(Root)) return Array.Empty<string>();

        return Directory.GetFiles(Root, SearchPattern)
            .OrderByDescending(File.GetLastWriteTime)
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();
    }

    // makes a new save, adds a number if the name is taken
    public static SaveData Create(string name, int seed, Difficulty difficulty)
    {
        string freeName = FreeName(name);
        WriteFile(freeName, seed, difficulty);
        return new SaveData(freeName, seed, difficulty);
    }

    // reads a save, defaults if the file is bad
    public static SaveData Load(string name)
    {
        SaveFile file = ReadFile(name);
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
        WriteFile(name, seed, difficulty);
    }

    public static void Delete(string name)
    {
        try { File.Delete(FilePath(name)); }
        catch (Exception) { } // file errors are ignored, no crash
    }

    // ------------------------------------------------------------ private
    private static string FilePath(string name)
    {
        return Path.Combine(Root, name + FileExtension);
    }

    private static void CreateFolder()
    {
        try { Directory.CreateDirectory(Root); }
        catch (Exception) { }
    }

    private static void WriteFile(string name, int seed, Difficulty difficulty)
    {
        CreateFolder();
        SaveFile file = new SaveFile { Seed = seed, Difficulty = difficulty };

        try { File.WriteAllText(FilePath(name), JsonSerializer.Serialize(file, Json)); }
        catch (Exception) { }
    }

    private static SaveFile ReadFile(string name)
    {
        try
        {
            string text = File.ReadAllText(FilePath(name));
            return JsonSerializer.Deserialize<SaveFile>(text, Json) ?? new SaveFile();
        }
        catch (Exception)
        {
            return new SaveFile();
        }
    }

    private static bool NameIsTaken(string name)
    {
        return File.Exists(FilePath(name));
    }

    // empty name becomes "Save", taken names become Name2, Name3...
    private static string FreeName(string name)
    {
        string trimmed = name.Trim();
        string baseName = trimmed == "" ? DefaultName : trimmed;
        string freeName = baseName;

        for (int number = FirstDuplicateNumber; NameIsTaken(freeName); number++)
        {
            freeName = baseName + number;
        }
        return freeName;
    }
}