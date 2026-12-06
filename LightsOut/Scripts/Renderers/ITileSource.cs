using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.Renderers;

public interface ITileSource
{
    int Width { get; }
    int Height { get; }
    TilemapTileset Tileset { get; set; }
    int? GetLocalTileId(int x, int y);
}
