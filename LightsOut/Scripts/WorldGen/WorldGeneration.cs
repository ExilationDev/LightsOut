using System;
using LightsOut.Scripts.Renderers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.WorldGen;

// generate the world
public class WorldGeneration : ITileSource
{
    public readonly DungeonGrid grid;
    public readonly DungeonGrid entityMarkers;
    public readonly int currentSeed;
    public readonly Random masterRng;

    DungeonGenerator generator;
    DungeonObject? mainRoom;
    DungeonObject? exitRoom;

    public int Width => grid.Width;
    public int Height => grid.Height;
    public TilemapTileset Tileset { get; set; }
    public int RoomCount { get => generator.Rooms.Count; }
    public int CandidateRoomCount { get => generator.CandidateRooms.Count; }
    public int TileSize { get; }

    public WorldGeneration(int seed, int tileSize = 16) {
        currentSeed = seed;
        masterRng = new Random(currentSeed);
        generator = new DungeonGenerator(masterRng, tileSize);

        grid = generator.Generate(300, 300, 100, 5, 20, 0.15);
        int count = generator.CandidateRooms.Count;
        int mainIndex = masterRng.Next(count);
        int exitIndex = masterRng.Next(count - 1);
        if (exitIndex >= mainIndex) exitIndex++;
        mainRoom = generator.CandidateRooms[mainIndex];
        exitRoom = generator.CandidateRooms[exitIndex];

        entityMarkers = DungeonEntitySpawner.GenerateMarkers(
            grid,
            [.. generator.CandidateRooms],
            GetMainRoom(),
            GetExitRoom(),
            0.90,
            30,
            masterRng
        );

        TileSize = tileSize;
    }

    // if main room hasn't been set up yet, get the first listed candidate room instead
    public DungeonObject GetMainRoom() => mainRoom ?? generator.CandidateRooms[0];

    // if exit room hasn't been set up yet, get the second listed candidate room instead
    public DungeonObject GetExitRoom() => exitRoom ?? generator.CandidateRooms[1];

    public void LoadContent(ContentManager content)
    {
        Tileset = content.Load<TilemapTileset>("sprites/data/tilesets/dungeongen_tileset1");
    }

    public void Update(GameTime gameTime) { }

    public void Draw(SpriteBatch spriteBatch, OrthographicCamera cam)
    {
        // Debug feature
        // generator.DrawTriangulateWithMST(spriteBatch);
    }

    public int? GetLocalTileId(int x, int y)
    {
        return grid.GetTile(x, y) switch
        {
            DungeonTile.Void => 3,
            DungeonTile.Room => 5,
            DungeonTile.Path => 10,
            _ => 0
        };
    }
}
