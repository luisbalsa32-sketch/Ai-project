using AIGame.Rendering.ImageProcessing;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class SpriteProcessorTests
{
    private static readonly Color Key = new(255, 0, 255);
    private static readonly Color Body = new(40, 90, 200);

    /// <summary>Key-colored image with a filled rectangle of <paramref name="fill"/>.</summary>
    private static PixelImage KeyImage(int width, int height, Rectangle rect, Color fill)
    {
        var image = new PixelImage(width, height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image[x, y] = rect.Contains(x, y) ? fill : Key;
            }
        }

        return image;
    }

    [Fact]
    public void RemoveKeyBackground_RemovesBorderConnectedKey_AndKeepsTheSprite()
    {
        PixelImage image = KeyImage(10, 10, new Rectangle(3, 3, 4, 4), Body);

        int removed = SpriteProcessor.RemoveKeyBackground(image, Key, tolerance: 10);

        Assert.Equal(100 - 16, removed);
        Assert.Equal(Color.Transparent, image[0, 0]);
        Assert.Equal(Body, image[4, 4]);
    }

    [Fact]
    public void RemoveKeyBackground_KeepsKeyColorEnclosedByTheSprite()
    {
        PixelImage image = KeyImage(10, 10, new Rectangle(2, 2, 6, 6), Body);
        image[4, 4] = Key; // a hole fully surrounded by the sprite

        SpriteProcessor.RemoveKeyBackground(image, Key, tolerance: 10);

        Assert.Equal(Key, image[4, 4]);
    }

    [Fact]
    public void RemoveKeyBackground_UsesTheTolerance_ForNoisyJpegBackgrounds()
    {
        PixelImage image = KeyImage(6, 6, new Rectangle(2, 2, 2, 2), Body);
        image[0, 0] = new Color(230, 25, 240);

        SpriteProcessor.RemoveKeyBackground(image, Key, tolerance: 30);

        Assert.Equal(Color.Transparent, image[0, 0]);
    }

    [Fact]
    public void Pipeline_SkipsBackgroundRemoval_WhenTheImageAlreadyHasAlpha()
    {
        PixelImage image = KeyImage(6, 6, new Rectangle(2, 2, 2, 2), Body);
        image[5, 5] = Color.Transparent;

        PixelImage prepared = SpritePipeline.PrepareCharacter(image, out CharacterArtReport report);

        Assert.True(report.HadTransparency);
        Assert.Equal(0, report.BackgroundRemoved);
        Assert.Equal(Key, prepared[0, 0]); // the magenta stays: the art's own alpha is trusted
    }

    [Fact]
    public void RemoveEnclosedKeyRegions_RemovesOnlyLargeRegions()
    {
        var image = new PixelImage(20, 20);
        for (int i = 0; i < image.Pixels.Length; i++)
        {
            image.Pixels[i] = Body;
        }

        for (int y = 2; y < 8; y++)
        {
            for (int x = 2; x < 8; x++)
            {
                image[x, y] = Key; // 36-pixel hole
            }
        }

        image[15, 15] = Key; // a single magenta pixel of the art

        int removed = SpriteProcessor.RemoveEnclosedKeyRegions(image, Key, tolerance: 10, minRegionSize: 10);

        Assert.Equal(36, removed);
        Assert.Equal(Color.Transparent, image[4, 4]);
        Assert.Equal(Key, image[15, 15]);
    }

    [Fact]
    public void CleanKeyFringe_RemovesPinkEdgePixels_AndKeepsInterior()
    {
        var image = new PixelImage(5, 1);
        image[0, 0] = Color.Transparent;
        image[1, 0] = new Color(220, 60, 210); // pink fringe touching the background
        image[2, 0] = Body;
        image[3, 0] = Body;
        image[4, 0] = Body;

        int removed = SpriteProcessor.CleanKeyFringe(image, tintThreshold: 90, minRedBlue: 140, strength: 0f);

        Assert.Equal(1, removed);
        Assert.Equal(Color.Transparent, image[1, 0]);
        Assert.Equal(Body, image[3, 0]);
    }

    [Fact]
    public void CropToContent_IsTight_WithZeroMargin()
    {
        var image = new PixelImage(10, 8);
        image[3, 2] = Body;
        image[6, 5] = Body;

        PixelImage cropped = SpriteProcessor.CropToContent(image);

        Assert.Equal(4, cropped.Width);
        Assert.Equal(4, cropped.Height);
        Assert.Equal(Body, cropped[0, 0]);
        Assert.Equal(Body, cropped[3, 3]);
    }

    [Fact]
    public void CropToContent_OfAnEmptyImage_IsOnePixel()
    {
        PixelImage cropped = SpriteProcessor.CropToContent(new PixelImage(5, 5));

        Assert.Equal(1, cropped.Width);
        Assert.Equal(1, cropped.Height);
    }

    [Fact]
    public void Downscale_ReachesTheTargetHeight_AndKeepsTheAspect()
    {
        var image = new PixelImage(300, 800);
        for (int i = 0; i < image.Pixels.Length; i++)
        {
            image.Pixels[i] = Body;
        }

        int width = SpriteProcessor.ScaledWidth(image.Width, image.Height, 32);
        PixelImage scaled = SpriteProcessor.DownscaleArea(image, width, 32, alphaThreshold: 0.5f);

        Assert.Equal(32, scaled.Height);
        Assert.Equal(12, scaled.Width); // 300 * 32 / 800
    }

    [Fact]
    public void Downscale_WithThreshold_GivesOnlyFullyOpaqueOrTransparentPixels()
    {
        var image = new PixelImage(64, 64);
        var random = new Random(3);
        for (int i = 0; i < image.Pixels.Length; i++)
        {
            image.Pixels[i] = random.Next(3) == 0 ? Color.Transparent : Body;
        }

        PixelImage scaled = SpriteProcessor.DownscaleArea(image, 7, 7, alphaThreshold: 0.5f);

        foreach (Color c in scaled.Pixels)
        {
            Assert.True(c.A == 0 || c.A == 255, $"alpha {c.A}");
        }
    }

    [Fact]
    public void Downscale_KeepsASolidColor_WithoutDarkeningFromTransparentPixels()
    {
        var image = new PixelImage(8, 8);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 6; x++)
            {
                image[x, y] = Body; // the rightmost 2 columns stay transparent
            }
        }

        PixelImage scaled = SpriteProcessor.DownscaleArea(image, 2, 2, alphaThreshold: 0.5f);

        Assert.Equal(Body, scaled[0, 0]);
        Assert.Equal(Body, scaled[1, 1]); // half covered: 50% alpha reaches the threshold, color is not darkened
    }

    [Fact]
    public void Downscale_BelowTheThreshold_IsTransparent()
    {
        var image = new PixelImage(4, 4);
        image[0, 0] = Body;

        PixelImage scaled = SpriteProcessor.DownscaleArea(image, 1, 1, alphaThreshold: 0.5f);

        Assert.Equal(Color.Transparent, scaled[0, 0]);
    }

    [Fact]
    public void Silhouette_IsWhite_WithTheSameAlphaMask()
    {
        var image = new PixelImage(2, 1);
        image[0, 0] = Body;

        PixelImage silhouette = SpriteProcessor.BuildSilhouette(image);

        Assert.Equal(Color.White, silhouette[0, 0]);
        Assert.Equal(0, silhouette[1, 0].A);
    }

    [Fact]
    public void Premultiply_ScalesColorByAlpha()
    {
        var image = new PixelImage(1, 1);
        image[0, 0] = new Color(200, 100, 50, 128);

        SpriteProcessor.Premultiply(image);

        Assert.Equal(new Color(100, 50, 25, 128), image[0, 0]);
    }

    [Fact]
    public void PaletteReducer_LimitsTheColorCount()
    {
        var image = new PixelImage(16, 16);
        for (int i = 0; i < image.Pixels.Length; i++)
        {
            image.Pixels[i] = new Color(i % 256, (i * 7) % 256, (i * 13) % 256);
        }

        PaletteReducer.Reduce(image, 4);

        var distinct = new HashSet<Color>(image.Pixels);
        Assert.InRange(distinct.Count, 1, 4);
    }

    [Fact]
    public void Ellipse_IsOpaqueAtTheCentre_AndClearAtTheCorners()
    {
        PixelImage ellipse = SpriteProcessor.BuildEllipse(16, 6);

        Assert.True(ellipse[8, 3].A > 200);
        Assert.Equal(0, ellipse[0, 0].A);
    }
}
