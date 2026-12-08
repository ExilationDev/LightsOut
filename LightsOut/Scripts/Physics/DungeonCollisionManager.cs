using System;
using System.Collections.Generic;
using Gum.Forms.Controls;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using SharpCompress.Common.Arj.Headers;

namespace LightsOut.Scripts.Physics;

public class DungeonCollisionManager
{
    private readonly World world;
    private readonly DungeonGrid dungeonGrid;
    private readonly int chunkSize;
    private readonly Dictionary<(int cx, int cy), Body> chunkBodies = new Dictionary<(int cx, int cy), Body>();

    public DungeonCollisionManager(World world, DungeonGrid dungeonGrid, int chunkSize)
    {
        this.world = world;
        this.dungeonGrid = dungeonGrid;
        this.chunkSize = chunkSize;
    }

    public void BuildAllChunks()
    {
        ClearAll();

        int chunksX = (int)Math.Ceiling(dungeonGrid.Width / (float)chunkSize);
        int chunksY = (int)Math.Ceiling(dungeonGrid.Height / (float)chunkSize);

        for (int cx = 0; cx < chunksX; cx++)
        {
            for (int cy = 0; cy < chunksY; cy++)
            {
                RebuildChunk(cx, cy);
            }
        }
    }

    public void RebuildChunk(int chunkX, int chunkY)
    {
        (int cx, int cy) key = (chunkX, chunkY);
        if (chunkBodies.TryGetValue(key, out Body existing))
        {
            world.Remove(existing);
            chunkBodies.Remove(key);
        }

        int startX = chunkX * chunkSize;
        int startY = chunkY * chunkSize;
        int endX = Math.Min(startX + chunkSize, dungeonGrid.Width);
        int endY = Math.Min(startY + chunkSize, dungeonGrid.Height);

        Body chunkBody = world.CreateBody(Vector2.Zero, 0f, BodyType.Static);

        float tileSim = PhysicsScale.ToSim(16);

        for (int y = startY; y < endY; y++)
        {
            int x = startX;
            while (x < endX)
            {
                if (dungeonGrid.GetTile(x, y) != DungeonTile.Void)
                {
                    x++;
                    continue;
                }

                int runStart = x;
                while (x < endX && dungeonGrid.GetTile(x, y) == DungeonTile.Void)
                {
                    x++;
                }

                int runLength = x - runStart;
                float widthSim = runLength * tileSim;
                float heightSim = tileSim;

                Vector2 centerSim = new(
                    (runStart + runLength * 0.5f - 1f) * tileSim,
                    (y + 0.5f - 1f) * tileSim);

                Fixture fixture = chunkBody.CreateRectangle(widthSim, heightSim, density: 1f, offset: centerSim);
                fixture.Friction = 0f;
                fixture.Restitution = 0f;
                fixture.Tag = DungeonTile.Void;
            }
        }

        if (chunkBody.FixtureList.Count > 0) chunkBodies[key] = chunkBody;
        else world.Remove(chunkBody);
    }

    public void RebuildAtCell(int cellX, int cellY)
    {
        int cx = cellX / chunkSize;
        int cy = cellY / chunkSize;
        RebuildChunk(cx, cy);
    }

    public void ClearAll()
    {
        foreach (Body body in chunkBodies.Values)
        {
            world.Remove(body);
        }
        chunkBodies.Clear();
    }
}
