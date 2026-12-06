using System;
using Gum.Forms.Controls;
using LightsOut.Scripts.WorldGen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Tilemaps;

namespace LightsOut.Scripts.Renderers;

public class GridRenderer
{
    private readonly int tileSize;
    private readonly Vector2 offset;

    public GridRenderer(int tileSize, Vector2 offset)
    {
        this.tileSize = tileSize;
        this.offset = offset;
    }

    public void Draw(SpriteBatch spriteBatch, ITileSource tileSource, OrthographicCamera cam)
    {
        RectangleF view = cam.BoundingRectangle;

        int left = (int)MathF.Max(0, MathF.Floor(view.Left / tileSize));
        int right = (int)MathF.Min(tileSource.Width - 1, MathF.Floor(view.Right / tileSize));
        int top = (int)MathF.Max(0, MathF.Floor(view.Top / tileSize));
        int bottom = (int)MathF.Min(tileSource.Height - 1, MathF.Floor(view.Bottom / tileSize));

        for (int i = left; i <= right; i++)
        {
            for (int j = top; j <= bottom; j++)
            {
                int? localId = tileSource.GetLocalTileId(i, j);
                if (!localId.HasValue) continue;

                Rectangle sourceRect = tileSource.Tileset.GetTileRegion(localId.Value);
                Vector2 worldPos = new Vector2(i * tileSize, j * tileSize);

                spriteBatch.Draw(tileSource.Tileset.Texture, worldPos, sourceRect, Color.White);
            }
        }
    }
}
