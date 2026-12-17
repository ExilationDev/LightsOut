using LightsOut.Scripts.Screens.File_menu;

namespace LightsOut.Game_Data;

// holds what the player picked, shared by everything
public static class GameSession
{
    public static string SaveName { get; set; } = "";
    public static int Seed { get; set; }
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public static GameProgress Progress { get; set; } = new GameProgress();

    public static float MusicVolume { get; set; } = 0.5f;
    public static float SfxVolume { get; set; } = 1f;

    // on/off switches from the Settings page
    public static bool SfxEnabled { get; set; } = true;
    public static bool MusicEnabled { get; set; } = true;
    public static bool VfxEnabled { get; set; } = true;

    // a save was picked or created
    public static void Begin(SaveData save)
    {
        SaveName = save.Name;
        Seed = save.Seed;
        Difficulty = save.Difficulty;
        Progress = save.Progress;
    }

    public static void SaveNow()
    {
        if (SaveName == "") return;
        SaveStorage.Save(new SaveData(SaveName, Seed, Difficulty) { Progress = Progress });
    }
}