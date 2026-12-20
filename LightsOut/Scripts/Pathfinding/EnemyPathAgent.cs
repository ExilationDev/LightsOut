using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Pathfinding;

public class EnemyPathAgent
{
    private readonly PathfindingGrid pathfindingGrid;
    private readonly List<Vector2> waypoints = new List<Vector2>();
    private readonly List<Vector2> tempPath = new List<Vector2>();

    private float repathCooldown;
    private float baseRepathInterval;
    private Point lastTargetTile = new Point(int.MinValue, int.MinValue);
    private int currentWaypointIndex;

    public EnemyPathAgent(PathfindingGrid pathfindingGrid, Random rng = null, float baseInterval = 0.25f)
    {
        rng ??= new Random();
        this.pathfindingGrid = pathfindingGrid;
        baseRepathInterval = baseInterval;

        repathCooldown = rng.NextSingle() * baseInterval;
    }

    public Vector2? GetNextWaypoint(Vector2 enemyPos, Vector2 targetPos, GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        repathCooldown -= dt;

        Point currentTargetTile = new Point(
            (int)MathF.Floor(targetPos.X / pathfindingGrid.TileSize),
            (int)MathF.Floor(targetPos.Y / pathfindingGrid.TileSize)
        );

        bool targetMovedTile = currentTargetTile != lastTargetTile;
        bool pathExhausted = currentWaypointIndex >= waypoints.Count;

        if (repathCooldown <= 0 && (targetMovedTile || pathExhausted))
        {
            lastTargetTile = currentTargetTile;
            repathCooldown = baseRepathInterval + ScaleByDistance(enemyPos, targetPos, pathfindingGrid.TileSize);

            if (pathfindingGrid.FindPath(enemyPos, targetPos, tempPath) && tempPath.Count > 0)
            {
                waypoints.Clear();
                waypoints.AddRange(tempPath);
                currentWaypointIndex = 0;
            }
        }

        return AdvanceWaypoint(enemyPos, pathfindingGrid.TileSize);
    }

    private Vector2? AdvanceWaypoint(Vector2 enemyPos, int tileSize)
    {
        if (currentWaypointIndex >= waypoints.Count)
            return null;

        float reachRadius = tileSize * 0.25f;
        Vector2 waypoint = waypoints[currentWaypointIndex];

        if (Vector2.DistanceSquared(enemyPos, waypoint) <= reachRadius * reachRadius)
        {
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Count)
                return null;
            waypoint = waypoints[currentWaypointIndex];
        }

        return waypoint;
    }

    private float ScaleByDistance(Vector2 a, Vector2 b, float tileSize)
    {
        float distTiles = Vector2.Distance(a, b) / tileSize;
        if (distTiles > 15f) return 0.5f;
        if (distTiles > 8f) return 0.2f;
        return 0f;
    }
}
