using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DelaunatorSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary;

namespace LightsOut.Scripts.WorldGen;

/// <summary>
/// The TKdev Dungeon Generator Algorithm
/// </summary>
class DungeonGenerator
{
    public Delaunator Delaunator { get; private set; }
    public List<DungeonObject> Rooms { get; private set; }
    public List<DungeonObject> CandidateRooms { get; private set; }
    public List<DungeonObject> Pathway { get; private set; }
    public Random MasterRng { get; private set; }

    private List<(Vector2, Vector2)> mstLines;
    private int tileSize;

    // The generator
    public DungeonGenerator(Random rng, int tileSize)
    {
        MasterRng = rng;
        this.tileSize = tileSize;
    }

    public DungeonGrid Generate(int width, int height, int roomCount = 25, int minRoomSize = 4, int maxRoomSize = 9, double excessThreshold = 0.15)
    {
        DungeonGrid grid = new DungeonGrid(width, height);

        List<DungeonObject> rooms = SpawnClusteredRooms(width, height, roomCount, minRoomSize, maxRoomSize, MasterRng);

        SeparateRooms(rooms);

        Rooms = rooms;
        CandidateRooms = new List<DungeonObject>();
        Pathway = new List<DungeonObject>();
        ListMainRooms();
        BuildTriangulate(excessThreshold);

        foreach (DungeonObject room in CandidateRooms)
        {
            if (IsInsideGrid(room, width, height))
            {
                CarveRoom(grid, room);
            }
        }

        foreach (DungeonObject room in Pathway)
        {
            if (IsInsideGrid(room, width, height))
            {
                CarvePathway(grid, room);
            }
        }

        // carve l-shaped pathways
        Dictionary<IPoint, int> pointIndex = new Dictionary<IPoint, int>();
        for (int i = 0; i < Delaunator.Points.Length; i++) pointIndex[Delaunator.Points[i]] = i;

        List<Edge> edges = new List<Edge>();
        foreach (IEdge edge in Delaunator.GetEdges())
        {
            int u = pointIndex[edge.P];
            int v = pointIndex[edge.Q];

            float dx = (float)(edge.Q.X - edge.P.X);
            float dy = (float)(edge.Q.Y - edge.P.Y);
            edges.Add(new Edge(u, v, dx * dx + dy * dy));
        }

        DungeonPathwayCarver.CarvePathways(grid, Delaunator, edges, MasterRng, 10);

        return grid;
    }

    private List<DungeonObject> SpawnClusteredRooms(int gridWidth, int gridHeight, int count, int minSize, int maxSize, Random rng)
    {
        var rooms = new List<DungeonObject>(count);
        var gridCenter = new Vector2(gridWidth * 0.5f, gridHeight * 0.5f);
        float spawnRadius = MathF.Min(gridWidth, gridHeight) * 0.15f;

        for (int i = 0; i < count; i++)
        {
            int w = rng.Next(minSize, maxSize + 1);
            int h = rng.Next(minSize, maxSize + 1);

            Vector2 offset = RandomPoint.GetRandomPointInCircle(spawnRadius, rng);
            float x = gridCenter.X + offset.X - (w * 0.5f);
            float y = gridCenter.Y + offset.Y - (h * 0.5f);

            rooms.Add(new DungeonObject(x, y, w, h));
        }

        return rooms;
    }

    private bool IsInsideGrid(DungeonObject room, int gridWidth, int gridHeight)
    {
        return room.GridX >= 1 &&
               room.GridY >= 1 &&
               room.GridRight <= gridWidth - 1 &&
               room.GridBottom <= gridHeight - 1;
    }

    private void CarveRoom(DungeonGrid grid, DungeonObject room)
    {
        for (int y = room.GridY; y < room.GridBottom; y++)
        {
            for (int x = room.GridX; x < room.GridRight; x++)
            {
                grid.SetTile(x, y, DungeonTile.Room);
            }
        }
    }

    private void CarvePathway(DungeonGrid grid, DungeonObject pathway)
    {
        for (int y = pathway.GridY; y < pathway.GridBottom; y++)
        {
            for (int x = pathway.GridX; x < pathway.GridRight; x++)
            {
                grid.SetTile(x, y, DungeonTile.Path);
            }
        }
    }

    // Separation Steering
    private void SeparateRooms(List<DungeonObject> rooms, float buffer = 1f, float stepSpeed = 0.5f, int maxIterations = 500)
    {
        for (int iter = 0; iter < maxIterations; iter++)
        {
            bool anyOverlap = false;
            Vector2[] forces = new Vector2[rooms.Count];

            for (int i = 0; i < rooms.Count; i++)
            {
                Vector2 steering = Vector2.Zero;
                int neighborCount = 0;

                for (int j = 0; j < rooms.Count; j++)
                {
                    if (i == j) continue;

                    if (rooms[i].Overlaps(rooms[j], buffer))
                    {
                        anyOverlap = true;
                        neighborCount++;

                        Vector2 away = new Vector2(
                            rooms[i].CenterX - rooms[j].CenterX,
                            rooms[i].CenterY - rooms[j].CenterY
                        );

                        if (away.LengthSquared() < 0.0001f)
                        {
                            double jitterAngle = MasterRng.NextDouble() * Math.PI * 2.0;
                            away = new Vector2(MathF.Cos((float)jitterAngle), MathF.Sin((float)jitterAngle));
                        }
                        else
                        {
                            away = Vector2.Normalize(away);
                        }

                        steering += away;
                    }
                }

                if (neighborCount > 0)
                {
                    steering /= neighborCount;
                    if (steering.LengthSquared() > 0.0001f)
                        forces[i] = Vector2.Normalize(steering) * stepSpeed;
                }
            }

            if (!anyOverlap)
                break;

            for (int i = 0; i < rooms.Count; i++)
            {
                DungeonObject room = rooms[i];
                room.X += forces[i].X;
                room.Y += forces[i].Y;
                rooms[i] = room;
            }
        }
    }

    // List all Candidate Rooms by mean size
    private void ListMainRooms()
    {
        int widthMean = 0;
        int heightMean = 0;
        foreach (DungeonObject room in Rooms)
        {
            widthMean += room.Width;
            heightMean += room.Height;
        }
        widthMean /= Rooms.Count;
        heightMean /= Rooms.Count;

        foreach (DungeonObject room in Rooms)
        {
            if (room.Width > widthMean * 1.25f && room.Height > heightMean * 1.25f) CandidateRooms.Add(room);
            else Pathway.Add(room);
        }
    }

    // Delaunay Triangulation
    private void BuildTriangulate(double excessThreshold)
    {
        IPoint[] points = CandidateRooms
            .Select(p => (IPoint)new DelaunatorSharp.Point(p.CenterX, p.CenterY))
            .ToArray();

        Delaunator = new Delaunator(points);
        mstLines = DelaunayMST.BuildMST(Delaunator, tileSize, excessThreshold, MasterRng);
    }

    public void DrawTriangulate(SpriteBatch spriteBatch)
    {
        if (Rooms.Count < 1)
            throw new Exception("""
                Could not draw triangulation edges of the dungeon structure because there are no rooms.
                Did you forget to call DungeonGenerator.Generate() before drawing?
                Or did you forget to tweak room size and set necessary rooms?
            """);

        Texture2D pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
        pixel.SetData([Color.White]);

        Delaunator.ForEachTriangleEdge(e =>
        {
            Vector2 start = new Vector2((float)e.P.X * tileSize, (float)e.P.Y * tileSize);
            Vector2 end = new Vector2((float)e.Q.X * tileSize, (float)e.Q.Y * tileSize);

            Vector2 delta = end - start;
            float length = delta.Length();
            float rotation = (float)Math.Atan2(delta.Y, delta.X);

            spriteBatch.Draw(
                pixel,
                start,
                null,
                Color.LimeGreen,
                rotation,
                new Vector2(0f, 0.5f),
                new Vector2(length, 5),
                SpriteEffects.None,
                0f
            );
        });
    }

    public void DrawTriangulateWithMST(SpriteBatch spriteBatch)
    {
        // TODO: Implement MST from a Delaunay Graph
        if (Rooms.Count < 1)
            throw new Exception("""
                Could not draw triangulation edges of the dungeon structure because there are no rooms.
                Did you forget to call DungeonGenerator.Generate() before drawing?
                Or did you forget to tweak room size and set necessary rooms?
            """);

        Texture2D pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
        pixel.SetData([Color.White]);

        foreach ((Vector2 start, Vector2 end) in mstLines)
        {
            Vector2 delta = end - start;
            float length = delta.Length();
            float rotation = (float)Math.Atan2(delta.Y, delta.X);

            spriteBatch.Draw(
                pixel,
                start,
                null,
                Color.LimeGreen,
                rotation,
                new Vector2(0f, 0.5f),
                new Vector2(length, 5),
                SpriteEffects.None,
                0f
            );
        }
    }
}
