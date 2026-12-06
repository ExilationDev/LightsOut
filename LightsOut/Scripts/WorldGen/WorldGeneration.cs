using System;
using LightsOut.Scripts.Renderers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.WorldGen;

class WorldGeneration : ITileSource
{
    DungeonGrid grid;
    DungeonGenerator generator;
    Random masterRng;

    DungeonObject? mainRoom;

    int tileSize;

    public int Width => grid.Width;
    public int Height => grid.Height;
    public TilemapTileset Tileset { get; set; }

    public WorldGeneration(int seed, int tileSize = 16) {
        masterRng = new Random(seed);
        this.tileSize = tileSize;
    }

    // if main room hasn't been set up yet, get the first listed candidate room instead
    public DungeonObject GetMainRoom() => mainRoom ?? generator.CandidateRooms[0];

    public void LoadContent(ContentManager content)
    {
        Tileset = content.Load<TilemapTileset>("sprites/data/dungeongen_tileset1");
        generator = new DungeonGenerator(masterRng, tileSize);
        grid = generator.Generate(300, 300, 100, 5, 20, 0.15);
        mainRoom = generator.CandidateRooms[masterRng.Next(generator.CandidateRooms.Count)];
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
