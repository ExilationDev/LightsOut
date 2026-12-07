using System;
using System.Collections.Generic;
using LightsOut.Scripts.Renderers;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;
using SharpCompress.Common.Arj.Headers;

namespace LightsOut.Scripts.DualGridSystem;

public class DualGridTilemap : ITileSource
{
    public readonly int TILE_SIZE;
    public readonly int HALF_TILE_SIZE;

    private static readonly Dictionary<FourGridNeighbor, int> neighborsToAtlasCoord = new Dictionary<FourGridNeighbor, int> {
        { FourGridNeighbor.AllCorners,                  6  },
        { FourGridNeighbor.OuterBottomRightCorner,      13  },
        { FourGridNeighbor.OuterBottomLeftCorner,       0   },
        { FourGridNeighbor.OuterTopRightCorner,         8   },
        { FourGridNeighbor.OuterTopLeftCorner,          15  },
        { FourGridNeighbor.RightEdge,                   1   },
        { FourGridNeighbor.LeftEdge,                    11  },
        { FourGridNeighbor.BottomEdge,                  3   },
        { FourGridNeighbor.TopEdge,                     9   },
        { FourGridNeighbor.InnerBottomRightCorner,      5   },
        { FourGridNeighbor.InnerBottomLeftCorner,       2   },
        { FourGridNeighbor.InnerTopRightCorner,         10  },
        { FourGridNeighbor.InnerTopLeftCorner,          7   },
        { FourGridNeighbor.BottomLeftTopRightCorners,   14  },
        { FourGridNeighbor.TopLeftBottomRightCorners,   4   },
        { FourGridNeighbor.NoCorners,                   12   }
    };

    public readonly DungeonGrid grid;
    private readonly Func<DungeonTile, bool> isFilled;
    // private readonly int?[,] cachedTileIds;
    public int Width => grid.Width + 1;
    public int Height => grid.Height + 1;
    public TilemapTileset Tileset { get; set; }

    public DualGridTilemap(DungeonGrid dungeonGrid, params DungeonTile[] targetTypes)
    {
        grid = dungeonGrid;
        isFilled = tile => Array.IndexOf(targetTypes, tile) >= 0;
        // cachedTileIds = new int?[Width, Height];
    }

    public void LoadContent(ContentManager content, string tilesetAssetName)
    {
        Tileset = content.Load<TilemapTileset>(tilesetAssetName);
    }

    public void Update(GameTime gameTime) { }

    public void Draw(SpriteBatch spriteBatch, OrthographicCamera cam) { }

    public int? GetLocalTileId(int x, int y)
    {
        return neighborsToAtlasCoord.GetValueOrDefault(GetNeighborPattern(x, y), 6);
    }

    private FourGridNeighbor GetNeighborPattern(int x, int y)
    {
        int tl = IsFilled(x,     y)     ? 1 : 0;
        int tr = IsFilled(x + 1, y)     ? 1 : 0;
        int bl = IsFilled(x,     y + 1) ? 1 : 0;
        int br = IsFilled(x + 1, y + 1) ? 1 : 0;

        return new FourGridNeighbor(tl, tr, bl, br);
    }

    private bool IsFilled(int x, int y)
    {
        return grid.IsInBounds(x, y) && isFilled(grid.GetTile(x, y));
    }
}

public readonly record struct FourGridNeighbor(int TopLeft, int TopRight, int BottomLeft, int BottomRight)
{
    public int ToMask() => (TopLeft << 0) | (TopRight << 1) | (BottomLeft << 2) | (BottomRight << 3);

    public static readonly FourGridNeighbor AllCorners                  = new FourGridNeighbor(1, 1, 1, 1);
    public static readonly FourGridNeighbor OuterBottomRightCorner      = new FourGridNeighbor(0, 0, 0, 1);
    public static readonly FourGridNeighbor OuterBottomLeftCorner       = new FourGridNeighbor(0, 0, 1, 0);
    public static readonly FourGridNeighbor OuterTopRightCorner         = new FourGridNeighbor(0, 1, 0, 0);
    public static readonly FourGridNeighbor OuterTopLeftCorner          = new FourGridNeighbor(1, 0, 0, 0);
    public static readonly FourGridNeighbor RightEdge                   = new FourGridNeighbor(0, 1, 0, 1);
    public static readonly FourGridNeighbor LeftEdge                    = new FourGridNeighbor(1, 0, 1, 0);
    public static readonly FourGridNeighbor BottomEdge                  = new FourGridNeighbor(0, 0, 1, 1);
    public static readonly FourGridNeighbor TopEdge                     = new FourGridNeighbor(1, 1, 0, 0);
    public static readonly FourGridNeighbor InnerBottomRightCorner      = new FourGridNeighbor(0, 1, 1, 1);
    public static readonly FourGridNeighbor InnerBottomLeftCorner       = new FourGridNeighbor(1, 0, 1, 1);
    public static readonly FourGridNeighbor InnerTopRightCorner         = new FourGridNeighbor(1, 1, 0, 1);
    public static readonly FourGridNeighbor InnerTopLeftCorner          = new FourGridNeighbor(1, 1, 1, 0);
    public static readonly FourGridNeighbor BottomLeftTopRightCorners   = new FourGridNeighbor(0, 1, 1, 0);
    public static readonly FourGridNeighbor TopLeftBottomRightCorners   = new FourGridNeighbor(1, 0, 0, 1);
    public static readonly FourGridNeighbor NoCorners                   = new FourGridNeighbor(0, 0, 0, 0);
}
