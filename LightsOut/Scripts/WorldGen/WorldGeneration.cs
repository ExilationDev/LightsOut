using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.WorldGen;

class WorldGeneration
{
    DungeonGrid grid;
    DungeonGenerator generator;
    TilemapTileset tileSet;
    Random masterRng;

    DungeonObject mainRoom;

    int tileSize;

    public WorldGeneration(int seed, int tileSize = 16) {
        masterRng = new Random(seed);
        this.tileSize = tileSize;
    }

    public DungeonObject GetMainRoom() => mainRoom;

    public void LoadContent(ContentManager content)
    {
        tileSet = content.Load<TilemapTileset>("sprites/data/dungeongen_tileset1");
        generator = new DungeonGenerator(masterRng, tileSize);
        grid = generator.Generate(300, 300, 100, 5, 20, 0.15);
        mainRoom = generator.CandidateRooms[masterRng.Next(generator.CandidateRooms.Count)];
    }

    public void Update(GameTime gameTime) { }

    public void Draw(SpriteBatch spriteBatch, OrthographicCamera cam)
    {
        RectangleF view = cam.BoundingRectangle;

        int left = (int)MathF.Max(0, MathF.Floor(view.Left / tileSize));
        int right = (int)MathF.Min(grid.Width - 1, MathF.Floor(view.Right / tileSize));
        int top = (int)MathF.Max(0, MathF.Floor(view.Top / tileSize));
        int bottom = (int)MathF.Min(grid.Height - 1, MathF.Floor(view.Bottom / tileSize));

        for (int i = left; i <= right; i++)
        {
            for (int j = top; j <= bottom; j++)
            {
                int localId = (int)grid.GetTile(i, j);

                Texture2DRegion region = new Texture2DRegion(tileSet.Texture, tileSet.GetTileRegion(localId));
                Vector2 worldPos = new Vector2(i * tileSize, j * tileSize);

                spriteBatch.Draw(region, worldPos, Color.White);
            }
        }

        // generator.DrawTriangulateWithMST(spriteBatch);
    }
}
