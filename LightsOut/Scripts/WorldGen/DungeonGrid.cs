namespace LightsOut.Scripts.WorldGen;

public enum DungeonTile
{
    None = -1,
    Void = 3,
    Room = 5,
    Path = 10
}

public class DungeonGrid
{
    private readonly DungeonTile[,] tiles;
    public int Width { get; }
    public int Height { get; }

    public DungeonGrid(int width, int height)
    {
        Width = width;
        Height = height;
        tiles = new DungeonTile[width, height];
        for (int i = 0; i < width; i++)
        {
            for (int j = 0; j < height; j++)
            {
                SetTile(i, j, DungeonTile.Void);
            }
        }
    }

    public DungeonTile GetTile(int x, int y) => tiles[x, y];
    public void SetTile(int x, int y, DungeonTile tile)
    {
        if (x >= 1 && x < Width - 1 && y >= 1 && y < Height - 1) tiles[x, y] = tile;
    }
    public bool IsInBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;
}
