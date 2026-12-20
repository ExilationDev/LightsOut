using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.WorldGen;

// spawn some entities lol
public static class DungeonEntitySpawner
{
    public static DungeonGrid GenerateMarkers(
        DungeonGrid tilemap,
        IReadOnlyList<DungeonObject> keptRooms,
        DungeonObject enterRoom,
        DungeonObject exitRoom,
        double chestChancePerRoom = 0.65,
        int enemyCount = 15,
        Random? rng = null)
    {
        rng ??= new Random();
        int width = tilemap.Width;
        int height = tilemap.Height;

        DungeonGrid markerGrid = new DungeonGrid(width, height);
        HashSet<Point> occupied = new HashSet<Point>();

        foreach (var room in keptRooms)
        {
            if (IsSameRoom(room, enterRoom))
                continue;

            if (IsSameRoom(room, exitRoom))
            {
                markerGrid.SetTile(room.GridCenterX, room.GridCenterY, DungeonTile.Portal);
                continue;
            }

            if (rng.NextDouble() > chestChancePerRoom)
                continue;

            var validChestTiles = new List<Point>();
            int minX = room.Width >= 4 ? room.GridX + 1 : room.GridX;
            int maxX = room.Width >= 4 ? room.GridRight - 1 : room.GridRight;
            int minY = room.Height >= 4 ? room.GridY + 1 : room.GridY;
            int maxY = room.Height >= 4 ? room.GridBottom - 1 : room.GridBottom;

            for (int x = minX; x < maxX; x++)
            {
                for (int y = minY; y < maxY; y++)
                {
                    var pt = new Point(x, y);
                    if (tilemap.GetTile(x, y) == DungeonTile.Room && !occupied.Contains(pt))
                    {
                        validChestTiles.Add(pt);
                    }
                }
            }

            if (validChestTiles.Count > 0)
            {
                Point chosen = validChestTiles[rng.Next(validChestTiles.Count)];
                markerGrid.SetTile(chosen.X, chosen.Y, DungeonTile.Chest);
                occupied.Add(chosen);
            }
        }

        var validEnemyTiles = new List<Point>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                DungeonTile tile = tilemap.GetTile(x, y);
                if (tile != DungeonTile.Room && tile != DungeonTile.Path)
                    continue;

                if (ContainsGridPoint(enterRoom, x, y))
                    continue;

                var pt = new Point(x, y);
                if (!occupied.Contains(pt))
                {
                    validEnemyTiles.Add(pt);
                }
            }
        }

        int spawns = Math.Min(enemyCount, validEnemyTiles.Count);
        for (int i = 0; i < spawns; i++)
        {
            int swapIndex = rng.Next(i, validEnemyTiles.Count);
            (validEnemyTiles[i], validEnemyTiles[swapIndex]) = (validEnemyTiles[swapIndex], validEnemyTiles[i]);

            Point pos = validEnemyTiles[i];
            markerGrid.SetTile(pos.X, pos.Y, DungeonTile.Enemy);
            occupied.Add(pos);
        }

        return markerGrid;
    }

    private static bool IsSameRoom(DungeonObject a, DungeonObject b)
    {
        return a.GridX == b.GridX &&
               a.GridY == b.GridY &&
               a.Width == b.Width &&
               a.Height == b.Height;
    }

    private static bool ContainsGridPoint(DungeonObject room, int x, int y)
    {
        return x >= room.GridX && x < room.GridRight &&
               y >= room.GridY && y < room.GridBottom;
    }
}
