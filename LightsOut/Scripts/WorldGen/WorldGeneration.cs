using System;
using LightsOut.Scripts.Renderers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.WorldGen;

public class WorldGeneration : ITileSource
{
    public readonly DungeonGrid grid;
    public readonly int currentSeed;
    public readonly Random masterRng;

    DungeonGenerator generator;
    DungeonObject? mainRoom;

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
        mainRoom = generator.CandidateRooms[masterRng.Next(generator.CandidateRooms.Count)];

        TileSize = tileSize;
    }

    // if main room hasn't been set up yet, get the first listed candidate room instead
    public DungeonObject GetMainRoom() => mainRoom ?? generator.CandidateRooms[0];

    public void LoadContent(ContentManager content)
    {
        Tileset = content.Load<TilemapTileset>("sprites/data/dungeongen_tileset1");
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
