using System.Drawing;
using System.Drawing.Imaging;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering;
using AIGame.Rendering.ImageProcessing;
using AIGame.WindowsDX12;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace AIGame.Tests;

public sealed class SpriteLoadingTests : IDisposable
{
    private readonly string _baseDirectory;

    public SpriteLoadingTests()
    {
        _baseDirectory = Path.Combine(Path.GetTempPath(), "aigame-sprite-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_baseDirectory, GameConfig.Sprites.Folder));
    }

    public void Dispose() => Directory.Delete(_baseDirectory, recursive: true);

    private string SpriteFolder => Path.GetFullPath(Path.Combine(_baseDirectory, GameConfig.Sprites.Folder));

    private void Touch(string fileName) => File.WriteAllBytes(Path.Combine(SpriteFolder, fileName), new byte[] { 1 });

    // ---- The actual bug: an empty decode silently became an invisible 1x1 sprite ----

    private static PixelImage OpaqueMageOnMagenta()
    {
        var image = new PixelImage(20, 30);
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                bool body = x >= 6 && x < 14 && y >= 4;
                image[x, y] = body ? new XnaColor(60, 60, 200) : GameConfig.Sprites.KeyColor;
            }
        }

        return image;
    }

    [Fact]
    public void EmptyDecode_IsRefused_InsteadOfBecomingAnInvisibleSprite()
    {
        var emptyReadBack = new PixelImage(20, 30); // what an early GPU read-back returned: every pixel transparent

        bool ok = SpritePipeline.TryPrepareCharacter(emptyReadBack, out _, out _, out string? failure);

        Assert.False(ok);
        Assert.Equal(SpritePipeline.BlankImageReason, failure);
        Assert.True(SpritePipeline.IsBlank(emptyReadBack));
    }

    [Fact]
    public void RealArt_IsPreparedExactlyAsBefore()
    {
        PixelImage expected = SpritePipeline.PrepareCharacter(OpaqueMageOnMagenta(), out CharacterArtReport expectedReport);

        bool ok = SpritePipeline.TryPrepareCharacter(OpaqueMageOnMagenta(), out PixelImage prepared, out CharacterArtReport report, out _);

        Assert.True(ok);
        Assert.Equal(expectedReport, report);
        Assert.Equal(expected.Pixels, prepared.Pixels);
        Assert.False(SpritePipeline.IsBlank(prepared));
    }

    [Fact]
    public void GdiDecoder_ReadsTheRealPixels_OfAnRgbPng()
    {
        string path = Path.Combine(SpriteFolder, "mage_arcane.png");
        using (var bitmap = new Bitmap(4, 3, PixelFormat.Format24bppRgb))
        {
            bitmap.SetPixel(0, 0, Color.FromArgb(255, 0, 255));
            bitmap.SetPixel(2, 1, Color.FromArgb(10, 20, 30));
            bitmap.Save(path, ImageFormat.Png);
        }

        PixelImage image = new GdiImageDecoder().Decode(path);

        Assert.Equal(4, image.Width);
        Assert.Equal(3, image.Height);
        Assert.Equal(new XnaColor(255, 0, 255, 255), image[0, 0]);
        Assert.Equal(new XnaColor(10, 20, 30, 255), image[2, 1]);
        Assert.False(SpritePipeline.IsBlank(image));
    }

    [Fact]
    public void GdiDecoder_Throws_OnABrokenFile()
    {
        Touch("broken.png");
        Assert.ThrowsAny<Exception>(() => new GdiImageDecoder().Decode(Path.Combine(SpriteFolder, "broken.png")));
    }

    // ---- Asset locator ----

    [Fact]
    public void Locator_FindsPngAndJpeg_CaseInsensitively_InTheGivenBaseDirectory()
    {
        Touch("mage_arcane.png");
        Touch("orc_arcane.jpeg");
        Touch("Lethora.jpeg");

        var locator = new SpriteAssetLocator(_baseDirectory, GameConfig.Sprites.Folder, GameConfig.Sprites.Extensions);

        Assert.True(locator.FolderExists);
        Assert.True(locator.TryFind("mage_arcane", out string mage));
        Assert.True(locator.TryFind("orc_arcane", out string orc));
        Assert.True(locator.TryFind("lethora", out string lethora));
        Assert.Equal(Path.Combine(SpriteFolder, "mage_arcane.png"), mage);
        Assert.Equal(Path.Combine(SpriteFolder, "orc_arcane.jpeg"), orc);
        Assert.EndsWith("Lethora.jpeg", lethora);
        Assert.StartsWith(_baseDirectory, lethora);
        Assert.False(locator.TryFind("dragon_fire", out _));
    }

    [Fact]
    public void Locator_TriesTheExtensionsInOrder()
    {
        Touch("ground_01.jpeg");
        Touch("ground_01.jpg");
        Touch("ground_01.png");

        var locator = new SpriteAssetLocator(_baseDirectory, GameConfig.Sprites.Folder, GameConfig.Sprites.Extensions);

        Assert.Equal(new[] { ".png", ".jpg", ".jpeg" }, GameConfig.Sprites.Extensions);
        Assert.True(locator.TryFind("ground_01", out string path));
        Assert.EndsWith(".png", path);
    }

    [Fact]
    public void Locator_UsesTheBaseDirectory_NotTheWorkingDirectory()
    {
        Touch("only_in_base.png");
        Assert.NotEqual(Path.GetFullPath(Directory.GetCurrentDirectory()), Path.GetFullPath(_baseDirectory));

        var locator = new SpriteAssetLocator(_baseDirectory, GameConfig.Sprites.Folder, GameConfig.Sprites.Extensions);

        Assert.Equal(Path.GetFullPath(SpriteFolder), locator.FolderPath);
        Assert.True(locator.TryFind("only_in_base", out _));
        Assert.False(File.Exists(Path.Combine(Directory.GetCurrentDirectory(), GameConfig.Sprites.Folder, "only_in_base.png")));
    }

    // ---- Load summary ----

    [Fact]
    public void ExpectedAssets_AreThe17GameFiles()
    {
        Assert.Equal(17, GameConfig.Sprites.ExpectedAssets.Length);
        Assert.Contains("mage_arcane", GameConfig.Sprites.ExpectedAssets);
        Assert.Contains("lethora", GameConfig.Sprites.ExpectedAssets);
        Assert.Contains("ground_04", GameConfig.Sprites.ExpectedAssets);
        Assert.Equal(17, GameConfig.Sprites.ExpectedAssets.Distinct().Count());
    }

    [Fact]
    public void Summary_ListsExactlyTheMissingNames()
    {
        var report = new SpriteLoadReport(GameConfig.Sprites.ExpectedAssets);
        foreach (string name in GameConfig.Sprites.ExpectedAssets)
        {
            if (name == "orc_fire")
            {
                report.MarkMissing(name, "file not found");
            }
            else if (name != "ground_02")
            {
                report.MarkLoaded(name);
            }
        }

        report.Complete();

        Assert.Equal(15, report.LoadedCount);
        Assert.Equal(new[] { "orc_fire", "ground_02" }, report.Problems.Select(p => p.Name));
        string summary = report.FormatSummary();
        Assert.Contains("loaded 15/17", summary);
        Assert.Contains("orc_fire (file not found)", summary);
        Assert.Contains("ground_02 (not loaded)", summary);
        Assert.DoesNotContain("mage_arcane", summary);
    }

    [Fact]
    public void Summary_HasNoProblems_WhenAll17Loaded()
    {
        var report = new SpriteLoadReport(GameConfig.Sprites.ExpectedAssets);
        foreach (string name in GameConfig.Sprites.ExpectedAssets)
        {
            report.MarkLoaded(name);
        }

        report.Complete();

        Assert.False(report.HasProblems);
        Assert.Empty(report.Problems);
        Assert.Equal("[Sprites] loaded 17/17, none missing", report.FormatSummary());
    }

    // ---- Late binding and per-element lookup ----

    private sealed class FakeFrames
    {
        public FakeFrames(string name) => Name = name;

        public string Name { get; }
    }

    // Stands in for a renderer: it keeps the table it was given, never an entry, and looks up on every draw.
    private sealed class FakeRenderer
    {
        private readonly ElementTable<FakeFrames> _table;

        public FakeRenderer(ElementTable<FakeFrames> table) => _table = table;

        public string Draw(Element element) => _table.Get(element)?.Name ?? "placeholder";
    }

    [Fact]
    public void RendererCreatedBeforeLoading_DrawsTheRealSpriteOnceLoaded()
    {
        var table = new ElementTable<FakeFrames>();
        var renderer = new FakeRenderer(table);
        Assert.Equal("placeholder", renderer.Draw(Element.Arcane));

        table.Set(Element.Arcane, new FakeFrames("mage_arcane")); // loading finishes after the renderer exists

        Assert.Equal("mage_arcane", renderer.Draw(Element.Arcane));
    }

    [Fact]
    public void Lookup_ReturnsTheEntryOfEachElement()
    {
        var table = new ElementTable<FakeFrames>();
        for (int e = 0; e < GameConfig.Elements.Count; e++)
        {
            table.Set((Element)e, new FakeFrames(GameConfig.Sprites.PlayerFiles[e]));
        }

        Assert.Equal("mage_arcane", table.Get(Element.Arcane)!.Name);
        Assert.Equal("mage_fire", table.Get(Element.Fire)!.Name);
        Assert.Equal("mage_lightning", table.Get(Element.Lightning)!.Name);
        Assert.NotNull(table.Get(new Player().Element)); // the very first frame: the player starts Arcane
    }
}
