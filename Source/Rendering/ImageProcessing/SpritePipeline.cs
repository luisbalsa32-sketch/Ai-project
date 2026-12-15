using AIGame.Core;

namespace AIGame.Rendering.ImageProcessing;

/// <summary>The load-time processing chains for character art and ground tiles, with the values from GameConfig.Sprites.</summary>
public static class SpritePipeline
{
    /// <summary>
    /// Full-resolution steps, done once per file: key-color background removal (skipped if the art already has
    /// transparency), edge cleanup and the tight crop. The result is then scaled once per target height.
    /// </summary>
    public static PixelImage PrepareCharacter(PixelImage source, out CharacterArtReport report)
    {
        bool hadTransparency = SpriteProcessor.HasTransparency(source);
        int removed = 0;
        int fringe = 0;
        int enclosed = 0;
        if (!hadTransparency)
        {
            removed = SpriteProcessor.RemoveKeyBackground(source, GameConfig.Sprites.KeyColor, GameConfig.Sprites.KeyTolerance);
            enclosed = SpriteProcessor.RemoveEnclosedKeyRegions(
                source, GameConfig.Sprites.KeyColor, GameConfig.Sprites.EnclosedKeyTolerance, GameConfig.Sprites.EnclosedKeyMinRegion);
            fringe = SpriteProcessor.CleanKeyFringe(
                source, GameConfig.Sprites.FringeTintThreshold, GameConfig.Sprites.FringeMinRedBlue, GameConfig.Sprites.EdgeCleanupStrength);
        }

        PixelImage cropped = SpriteProcessor.CropToContent(source);
        report = new CharacterArtReport(hadTransparency, removed, enclosed, fringe, cropped.Width, cropped.Height);
        return cropped;
    }

    /// <summary>Downscales a prepared character to <paramref name="targetHeight"/>, hard alpha edges, optional palette, premultiplied.</summary>
    public static PixelImage ScaleCharacter(PixelImage prepared, int targetHeight)
    {
        int width = SpriteProcessor.ScaledWidth(prepared.Width, prepared.Height, targetHeight);
        PixelImage scaled = SpriteProcessor.DownscaleArea(prepared, width, targetHeight, GameConfig.Sprites.AlphaThreshold);
        PaletteReducer.Reduce(scaled, GameConfig.Sprites.PaletteSize);
        SpriteProcessor.Premultiply(scaled);
        return scaled;
    }

    /// <summary>Downscales a ground tile to the square tile size (area average, opaque, no palette change).</summary>
    public static PixelImage ScaleGround(PixelImage source) =>
        SpriteProcessor.DownscaleArea(source, GameConfig.Sprites.GroundTileSize, GameConfig.Sprites.GroundTileSize, alphaThreshold: null);
}
