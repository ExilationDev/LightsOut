using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DelaunatorSharp;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.WorldGen;

public static class DungeonPathwayCarver
{
    public static void CarvePathways(DungeonGrid grid, Delaunator delaunator, List<Edge> edges, Random rng, int corridorWidth = 2)
    {
        foreach (Edge edge in edges) {
            IPoint p = delaunator.Points[edge.U];
            IPoint q = delaunator.Points[edge.V];
                
            Vector2 start = new Vector2((int)Math.Round(p.X), (int)Math.Round(p.Y));
            Vector2 end = new Vector2((int)Math.Round(q.X), (int)Math.Round(q.Y));

            CarveLShapedCorridor(grid, start, end, rng, corridorWidth);
        }
    }

    public static void FilterCarveRooms(DungeonGrid grid, List<DungeonObject> noncandidateRooms, int minOverlaps = 2)
    {
        List<DungeonObject> includedRooms = new List<DungeonObject>();
        foreach (DungeonObject room in noncandidateRooms)
        {
            if (OverlapsPathway(grid, room, minOverlaps))
            {
                includedRooms.Add(room);
            }
        }

        foreach (DungeonObject room in includedRooms)
        {
            CarveRoom(grid, room, DungeonTile.Path);
        }
    }

    public static void CarveRoom(DungeonGrid grid, DungeonObject room, DungeonTile tile)
    {
        for (int y = room.GridY; y < room.GridBottom; y++)
        {
            for (int x = room.GridX; x < room.GridRight; x++)
            {
                grid.SetTile(x, y, tile);
            }
        }
    }

    private static void CarveLShapedCorridor(DungeonGrid grid, Vector2 start, Vector2 end, Random rng, int corridorWidth)
    {
        if (rng.Next(2) == 0)
        {
            // Horizontal-First
            CarveHorizontalTunnel(grid, (int)start.X, (int)end.X, (int)start.Y, corridorWidth);
            CarveVerticalTunnel(grid, (int)start.Y, (int)end.Y, (int)end.X, corridorWidth);
        }
        else
        {
            // Vertical-First
            CarveVerticalTunnel(grid, (int)start.Y, (int)end.Y, (int)start.X, corridorWidth);
            CarveHorizontalTunnel(grid, (int)start.X, (int)end.X, (int)end.Y, corridorWidth);
        }
    }

    private static void CarveHorizontalTunnel(DungeonGrid grid, int x1, int x2, int y, int width)
    {
        int minX = Math.Min(x1, x2);
        int maxX = Math.Max(x1, x2);
        int halfWidth = width / 2;

        for (int x = minX - halfWidth; x < maxX + halfWidth; x++)
        {
            for (int w = 0; w < width; w++)
            {
                if (grid.GetTile(x, y + w - halfWidth) != DungeonTile.Room) grid.SetTile(x, y + w - halfWidth, DungeonTile.Path);
            }
        }
    }

    private static void CarveVerticalTunnel(DungeonGrid grid, int y1, int y2, int x, int width)
    {
        int minY = Math.Min(y1, y2);
        int maxY = Math.Max(y1, y2);
        int halfWidth = width / 2;

        for (int y = minY - halfWidth; y < maxY + halfWidth; y++)
        {
            for (int w = 0; w < width; w++)
            {
                if (grid.GetTile(x + w - halfWidth, y) != DungeonTile.Room) grid.SetTile(x + w - halfWidth, y, DungeonTile.Path);
            }
        }
    }

    private static bool OverlapsPathway(DungeonGrid grid, DungeonObject room, int minOverlaps)
    {
        int overlaps = 0;
        for (int y = room.GridY; y < room.GridBottom; y++)
        {
            for (int x = room.GridX; x < room.GridRight; x++)
            {
                if (grid.GetTile(x, y) == DungeonTile.Path)
                {
                    overlaps++;
                    if (overlaps >= minOverlaps) return true;
                }
            }
        }
        return false;
    }
}
