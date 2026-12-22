using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using LightsOut.Scripts.Entities;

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
    public static GameProgress Progress { get; set; }       // null = fresh run
    public static Func<GameProgress> Capture { get; set; }  // the running game sets this, so a save can ask it for the progress
    public static float MusicVolume { get; set; } = StartMusicVolume;
    public static float SfxVolume { get; set; } = StartSfxVolume;

    // on/off switches from the Settings page
    public static bool SfxEnabled { get; set; } = true;
    public static bool MusicEnabled { get; set; } = true;
    public static bool VfxEnabled { get; set; } = true;

    // writes the current save file again (same name, seed and difficulty + the progress of the run)
    public static void SaveNow()
    {
        if (SaveName == "") return;

        if (Capture != null) Progress = Capture();
        SaveStorage.Save(SaveName, Seed, Difficulty, Progress);
    }
}

public record SaveData(string Name, int Seed, Difficulty Difficulty, GameProgress Progress = null);

// the SAVE STATE: what a run remembers. null in a save file = it has no state yet.
// The dungeon is not saved, it is rebuilt from the seed and the level.
// Enemies and chests are listed in the order the dungeon spawns them.
public class GameProgress
{
    public int Level { get; set; } = 1;   // the portal moves you up a level, so this is the portal progress
    public EntityProgress Player { get; set; }
    public int PlayerLevel { get; set; }          // player's level, XP and max HP
    public float PlayerXP { get; set; }
    public float PlayerMaxHealth { get; set; }    // 0 = old save without it
    public List<EntityProgress> Enemies { get; set; } = new();
    public List<EntityProgress> Chests { get; set; } = new();
}

// what the save picker shows under the list
public record SaveInfo(int Seed, Difficulty Difficulty, DateTime Saved, int? Level); // Level null = no save state

// Two different things:
//   SAVE FILE  = the named .json file (name, seed, difficulty)
//   SAVE STATE = the progress inside that file (GameProgress): level, player, enemies, chests
// New Game makes or replaces the save state of a file, Load Game reads it (no state = nothing to load)
// saves are json files in %AppData%\LightsOut\Saves\<name>.json
public static class SaveStorage
{
    public const string DefaultName = "Save";

    private const string GameFolder = "LightsOut";
    private const string SavesFolder = "Saves";
    private const string FileExtension = ".json";
    private const string SearchPattern = "*" + FileExtension;
    private const int FirstDuplicateNumber = 2; // taken names become Name(2), Name(3)...

    public const int MaxNameLength = 12;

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
        public GameProgress Progress { get; set; }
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

    // makes a new save file with a fresh save state, adds a number if the name is taken
    public static SaveData Create(string name, int seed, Difficulty difficulty)
    {
        string freeName = FreeName(name);
        GameProgress freshState = new GameProgress();
        WriteFile(freeName, seed, difficulty, freshState);
        return new SaveData(freeName, seed, difficulty, freshState);
    }

    // New Game on an existing save file: same file, a fresh save state (the old progress is replaced)
    public static SaveData StartOver(string name)
    {
        SaveData file = Load(name);
        GameProgress freshState = new GameProgress();
        WriteFile(name, file.Seed, file.Difficulty, freshState);
        return file with { Progress = freshState };
    }

    // reads a save, defaults if the file is bad
    public static SaveData Load(string name)
    {
        SaveFile file = ReadFile(name);
        return new SaveData(name, file.Seed, file.Difficulty, file.Progress);
    }

    // details for the save picker: seed, difficulty and when the file was saved
    public static SaveInfo GetInfo(string name)
    {
        SaveData data = Load(name);
        return new SaveInfo(data.Seed, data.Difficulty, File.GetLastWriteTime(FilePath(name)), data.Progress?.Level);
    }

    // renames a save file. A taken name becomes Name(2). Returns the name that was used
    public static string Rename(string oldName, string newName)
    {
        string finalName = FreeName(newName);
        // file errors are ignored, no crash
        try { File.Move(FilePath(oldName), FilePath(finalName)); }
        catch (Exception) { }

        return finalName;
    }

    // the name box rule: letters and numbers only, space becomes _, backspace erases
    public static string TypeInto(string name, char letter)
    {
        if (letter == '\b') return name.Substring(0, Math.Max(0, name.Length - 1));
        if (name.Length >= MaxNameLength || letter >= 128) return name;

        if (char.IsLetterOrDigit(letter)) return name + letter;
        return letter == ' ' ? name + '_' : name;
    }

    // writes a save again (same name), used by Save in the pause menu. Updates the "Saved" time
    // no progress given = keep the one already in the file
    public static void Save(string name, int seed, Difficulty difficulty, GameProgress progress = null)
    {
        WriteFile(name, seed, difficulty, progress ?? ReadFile(name).Progress);
    }

    public static void Delete(string name)
    {
        try { File.Delete(FilePath(name)); }
        catch (Exception) { }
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

    private static void WriteFile(string name, int seed, Difficulty difficulty, GameProgress progress)
    {
        CreateFolder();
        SaveFile file = new SaveFile { Seed = seed, Difficulty = difficulty, Progress = progress };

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

    // empty name becomes "Save", taken names become Name(2), Name(3)...
    public static string FreeName(string name)
    {
        string trimmed = name.Trim();
        string baseName = trimmed == "" ? DefaultName : trimmed;
        string freeName = baseName;

        for (int number = FirstDuplicateNumber; NameIsTaken(freeName); number++)
        {
            freeName = baseName + "(" + number + ")";
        }
        return freeName;
    }
}