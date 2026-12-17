using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using LightsOut.Scripts.Screens.File_menu;

namespace LightsOut.Game_Data;

public enum Difficulty { Easy, Normal, Hard }

// one save: who it is, how the world is made, and how far the run got
public record SaveData(string Name, int Seed, Difficulty Difficulty)
{
    public GameProgress Progress { get; init; } = new GameProgress();
}

// what the save picker shows under the list
public record SaveInfo(int Seed, Difficulty Difficulty, DateTime Saved);

// saves are json files in %AppData%\LightsOut\Saves\<name>.json
public static class SaveStorage
{
    public const string DefaultName = "Save";

    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LightsOut", "Saves");

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // what goes inside the file (the name is the file name). Missing fields get these defaults
    private class SaveFile
    {
        public int Seed { get; set; }
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;
        public GameProgress Progress { get; set; } = new GameProgress();
    }

    // newest first
    public static string[] ListSaves()
    {
        Directory.CreateDirectory(Root);
        return Directory.GetFiles(Root, "*.json")
            .OrderByDescending(File.GetLastWriteTime)
            .Select(Path.GetFileNameWithoutExtension)
            .ToArray();
    }

    // new save, adds a number if the name is taken
    public static SaveData Create(string name, int seed, Difficulty difficulty)
    {
        SaveData data = new SaveData(FreeName(name), seed, difficulty);
        Save(data);
        return data;
    }

    // defaults if the file is bad
    public static SaveData Load(string name)
    {
        SaveFile file = Read(name);
        return new SaveData(name, file.Seed, file.Difficulty) { Progress = file.Progress ?? new GameProgress() };
    }

    public static SaveInfo GetInfo(string name)
    {
        SaveData data = Load(name);
        return new SaveInfo(data.Seed, data.Difficulty, File.GetLastWriteTime(FilePath(name)));
    }

    // writes a temp file first, then swaps it in, so a crash never leaves a half-written save
    public static void Save(SaveData data)
    {
        SaveFile file = new SaveFile { Seed = data.Seed, Difficulty = data.Difficulty, Progress = data.Progress };
        try
        {
            Directory.CreateDirectory(Root);
            string temp = FilePath(data.Name) + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(file, Json));
            File.Move(temp, FilePath(data.Name), overwrite: true);
        }
        catch (Exception) { } // file errors are ignored, no crash
    }

    public static void Delete(string name)
    {
        try { File.Delete(FilePath(name)); }
        catch (Exception) { }
    }

    private static string FilePath(string name) => Path.Combine(Root, name + ".json");

    private static SaveFile Read(string name)
    {
        try { return JsonSerializer.Deserialize<SaveFile>(File.ReadAllText(FilePath(name)), Json) ?? new SaveFile(); }
        catch (Exception) { return new SaveFile(); }
    }

    // empty name becomes "Save", taken names become Name2, Name3...
    private static string FreeName(string name)
    {
        string baseName = name.Trim() == "" ? DefaultName : name.Trim();
        string free = baseName;
        for (int number = 2; File.Exists(FilePath(free)); number++) free = baseName + number;
        return free;
    }
}