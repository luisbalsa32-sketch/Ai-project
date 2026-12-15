using AIGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws the infinite ground: only the tiles over the visible rectangle, each variant chosen by
/// <see cref="GroundTileHash"/>. A missing variant is replaced by one that loaded; with none loaded (or tiles turned
/// off) the placeholder checkerboard is drawn instead.
/// </summary>
public sealed class GroundRenderer
{
    private readonly Texture2D?[] _tiles;
    private readonly WorldGridRenderer _fallback;
    private readonly bool _hasAnyTile;

    /// <summary>Creates the renderer over the library's ground tiles and the placeholder grid.</summary>
    public GroundRenderer(SpriteLibrary sprites, WorldGridRenderer fallback)
    {
        _fallback = fallback;
        _tiles = new Texture2D?[sprites.GroundTileCount];

        Texture2D? firstLoaded = null;
        for (int i = 0; i < _tiles.Length; i++)
        {
            firstLoaded ??= sprites.GetGroundTile(i);
        }

        for (int i = 0; i < _tiles.Length; i++)
        {
            _tiles[i] = sprites.GetGroundTile(i) ?? firstLoaded;
        }

        _hasAnyTile = firstLoaded is not null;
    }

    /// <summary>
    /// Draws the ground under <paramref name="visibleWorld"/>. Call inside a PointClamp batch whose transform is
    /// snapped to whole pixels, so neighbouring tiles meet without gaps.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle visibleWorld, bool useTiles)
    {
        if (!useTiles || !_hasAnyTile)
        {
            _fallback.Draw(spriteBatch, visibleWorld);
            return;
        }

        int tileSize = GameConfig.Sprites.GroundTileSize;
        int firstColumn = WorldGridRenderer.FloorDivide(visibleWorld.Left, tileSize);
        int lastColumn = WorldGridRenderer.FloorDivide(visibleWorld.Right - 1, tileSize);
        int firstRow = WorldGridRenderer.FloorDivide(visibleWorld.Top, tileSize);
        int lastRow = WorldGridRenderer.FloorDivide(visibleWorld.Bottom - 1, tileSize);

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int variant = GroundTileHash.PickVariant(column, row, GameConfig.Sprites.GroundVariantWeights);
                Texture2D tile = _tiles[variant]!;
                spriteBatch.Draw(tile, new Vector2(column * tileSize, row * tileSize), Color.White);
            }
        }
    }
}
