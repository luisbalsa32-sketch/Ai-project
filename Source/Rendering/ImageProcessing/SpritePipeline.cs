using System.Diagnostics.CodeAnalysis;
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

    /// <summary>Reason recorded for a decoded image without a single visible pixel.</summary>
    public const string BlankImageReason = "decoded image is empty (no visible pixels)";

    /// <summary>True if no pixel of <paramref name="image"/> is visible (a failed decode, never real art).</summary>
    public static bool IsBlank(PixelImage image) => SpriteProcessor.FindOpaqueBounds(image) is null;

    /// <summary>
    /// <see cref="PrepareCharacter"/>, refusing a blank image instead of turning it into an invisible 1x1 sprite.
    /// Returns false with the reason in <paramref name="failure"/>.
    /// </summary>
    public static bool TryPrepareCharacter(
        PixelImage source, out PixelImage prepared, out CharacterArtReport report, [NotNullWhen(false)] out string? failure)
    {
        if (IsBlank(source))
        {
            prepared = source;
            report = default;
            failure = BlankImageReason;
            return false;
        }

        prepared = PrepareCharacter(source, out report);
        if (IsBlank(prepared))
        {
            failure = "no character left after removing the background";
            return false;
        }

        failure = null;
        return true;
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
