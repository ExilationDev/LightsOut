namespace LightsOut.MenuSupport;

// Mga parte sa GameConfig. Parehas ang defaults sa config/game.json.

public class WindowConfig
{
    public string Title { get; set; } = "Lights Out";
    public int Width { get; set; } = 1280;
    public int Height { get; set; } = 720;
    public bool FullScreen { get; set; } = false;
    public bool Borderless { get; set; } = true;
    public bool AllowUserResizing { get; set; } = false; // fixed 1510 x 924
}

public class SceneConfig
{
    public int Width { get; set; } = 192;
    public int Height { get; set; } = 108;
    public string ClearColor { get; set; } = "#0B1830";
}

public class MenuConfig
{
    public string BackgroundPath { get; set; } = "ui/starting_screen";
    public float BackgroundFrameSeconds { get; set; } = 0.1f;

    // Art menu (Gum)
    public string GumFolder { get; set; } = "Gum";
    public string GumProjectFile { get; set; } = "MainMenu.gumx";
    public int GlowAlpha { get; set; } = 152;

    // true = mapuno ang window (ang sobra sa kilid maputol), false = makita tanan pero naay itom nga strips
    public bool FillWindow { get; set; } = true;
}

public class GameplayConfig
{
    public int ViewWidth { get; set; } = 640;
    public int ViewHeight { get; set; } = 360;
    public float CameraSmoothing { get; set; } = 10.0f;
    public string ClearColor { get; set; } = "#6495ED";
    public int WorldSeed { get; set; } = 0; // 0 = gamiton ang seed sa menu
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