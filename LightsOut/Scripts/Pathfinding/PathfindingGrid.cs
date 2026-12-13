using System;
using System.Collections.Generic;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Roy_T.AStar.Graphs;
using Roy_T.AStar.Grids;
using Roy_T.AStar.Paths;
using Roy_T.AStar.Primitives;

namespace LightsOut.Scripts.Pathfinding;

public class PathfindingGrid
{
    private readonly Grid grid;
    private readonly int tileSize;
    private readonly int cols;
    private readonly int rows;

    private bool[,] walkableMap;

    public PathfindingGrid(DungeonGrid logicalGrid, int tileSize)
    {
        cols = logicalGrid.Width;
        rows = logicalGrid.Height;
        this.tileSize = tileSize;
        walkableMap = new bool[cols, rows];

        GridSize gridSize = new GridSize(cols, rows);
        Size cellSize = new Size(Distance.FromMeters(tileSize), Distance.FromMeters(tileSize));

        grid = Grid.CreateGridWithLateralAndDiagonalConnections(
            gridSize,
            cellSize,
            Velocity.FromMetersPerSecond(1)
        );

        SyncWithLogicalGrid(logicalGrid);
    }

    public void SyncWithLogicalGrid(DungeonGrid logicalGrid)
    {
        for (int x = 0; x < cols - 1; x++)
        {
            for (int y = 0; y < rows - 1; y++)
            {
                bool topLeft = IsWalkable(logicalGrid.GetTile(x, y));
                bool topRight = IsWalkable(logicalGrid.GetTile(x + 1, y));
                bool bottomLeft = IsWalkable(logicalGrid.GetTile(x, y + 1));
                bool bottomRight = IsWalkable(logicalGrid.GetTile(x + 1, y + 1));

                bool isWalkable = topLeft && topRight && bottomLeft && bottomRight;
                walkableMap[x, y] = isWalkable;

                if (!isWalkable)
                {
                    var gridPos = new GridPosition(x, y);
                    grid.DisconnectNode(gridPos);
                    grid.RemoveDiagonalConnectionsIntersectingWithNode(gridPos);
                }
            }
        }
    }

    public List<Vector2> FindPath(Vector2 startWorld, Vector2 endWorld)
    {
        GridPosition? startGrid = GetNearestWalkableNode(WorldToGrid(startWorld));
        GridPosition? endGrid = GetNearestWalkableNode(WorldToGrid(endWorld));

        if (startGrid == null || endGrid == null)
            return new List<Vector2>();

        PathFinder pathFinder = new PathFinder();
        Path path = pathFinder.FindPath(startGrid.Value, endGrid.Value, grid);
        List<Vector2> waypoints = new List<Vector2>(path.Edges.Count);

        if (startGrid.Value != WorldToGrid(startWorld))
        {
            waypoints.Add(GridToWorldCenter(startGrid.Value));
        }

        foreach (IEdge edge in path.Edges)
        {
            waypoints.Add(GridToWorldCenter(ToGridPosition(edge.End.Position)));
        }

        return waypoints;
    }

    private GridPosition? GetNearestWalkableNode(GridPosition origin, int maxSearchRadius = 2)
    {
        if (walkableMap[origin.X, origin.Y])
            return origin;

        GridPosition? bestNode = null;
        float bestDistSq = float.MaxValue;

        for (int dx = -maxSearchRadius; dx <= maxSearchRadius; dx++)
        {
            for (int dy = -maxSearchRadius; dy <= maxSearchRadius; dy++)
            {
                int checkX = origin.X + dx;
                int checkY = origin.Y + dy;

                if (checkX < 0 || checkX >= cols || checkY < 0 || checkY >= rows)
                    continue;

                if (walkableMap[checkX, checkY])
                {
                    float distSq = dx * dx + dy * dy;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestNode = new GridPosition(checkX, checkY);
                    }
                }
            }
        }

        return bestNode;
    }

    private GridPosition ToGridPosition(Position nodePos)
    {
        int x = (int)MathF.Floor(nodePos.X / tileSize);
        int y = (int)MathF.Floor(nodePos.Y / tileSize);
        return new GridPosition(x, y);
    }

    private Vector2 GridToWorldCenter(GridPosition gridPos)
    {
        return new Vector2(
            (gridPos.X * tileSize) + (tileSize * 0.5f),
            (gridPos.Y * tileSize) + (tileSize * 0.5f)
        );
    }

    private GridPosition WorldToGrid(Vector2 worldPos)
    {
        int x = Math.Clamp((int)MathF.Floor(worldPos.X / tileSize), 0, cols - 1);
        int y = Math.Clamp((int)MathF.Floor(worldPos.Y / tileSize), 0, rows - 1);
        return new GridPosition(x, y);
    }

    private bool IsWalkable(DungeonTile tile)
    {
        return tile != DungeonTile.Void;
    }
}
