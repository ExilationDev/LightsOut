namespace LightsOut.Scripts;

// The parts of GameConfig. The default values are the same as in config/game.json.
// Colors are text like "#0B1830" (use GameConfig.ParseColor to turn them into a Color).

public class WindowConfig
{
    public string Title { get; set; } = "Lights Out";
    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public bool FullScreen { get; set; } = false;
    public bool Borderless { get; set; } = true;
    public bool AllowUserResizing { get; set; } = true;
}

public class SceneConfig
{
    public int Width { get; set; } = 192;
    public int Height { get; set; } = 108;
    public string ClearColor { get; set; } = "#0B1830";
}

/// <summary>The art main menu (Gum) only needs the background picture and how fast it animates.</summary>
public class MenuConfig
{
    public string BackgroundPath { get; set; } = "ui/starting_screen";
    public float BackgroundFrameSeconds { get; set; } = 0.1f;
}

public class GameplayConfig
{
    public int ViewWidth { get; set; } = 640;
    public int ViewHeight { get; set; } = 360;
    public float CameraSmoothing { get; set; } = 10.0f;
    public string ClearColor { get; set; } = "#6495ED";
    public int WorldSeed { get; set; } = 0; // 0 = use the seed chosen in the menu
}

public class PlayerConfig
{
    public float Speed { get; set; } = 80.0f;
    public string AtlasPath { get; set; } = "sprites/data/jessiee";
    public string SpriteSheetPath { get; set; } = "sprites/jessiee_spritesheet";
    public string StartAnimation { get; set; } = "idle_back";
    public float StartX { get; set; } = 0;
    public float StartY { get; set; } = 0;
    public float InitialFacingX { get; set; } = 0;
    public float InitialFacingY { get; set; } = 1;
}