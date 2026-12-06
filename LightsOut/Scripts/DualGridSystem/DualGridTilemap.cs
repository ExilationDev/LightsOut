using System;
using System.Collections.Generic;
using LightsOut.Scripts.Renderers;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.DualGridSystem;

public class DualGridTilemap
{
    public readonly int TILE_SIZE;
    public readonly int HALF_TILE_SIZE;

    private static readonly (int, int)[] NEIGHBORS = [(0, 0), (1, 0), (0, 1), (1, 1)];
    private static readonly Dictionary<FourGridNeighbor, int> neighborsToAtlasCoord = new Dictionary<FourGridNeighbor, int> {
        { FourGridNeighbor.AllCorners,                  6   },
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
        { FourGridNeighbor.NoCorners,                   12  }
    };

    public DungeonGrid grid { get; set; }
    public TilemapTileset tileSet { get; set; }

    public DualGridTilemap()
    {

    }

    public void LoadContent(ContentManager content)
    {
        throw new NotImplementedException();
    }

    public void Update(GameTime gameTime)
    {
        throw new NotImplementedException();
    }

    public void Draw(SpriteBatch spriteBatch, OrthographicCamera cam)
    {
        throw new NotImplementedException();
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
