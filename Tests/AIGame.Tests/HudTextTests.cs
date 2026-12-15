using AIGame.Core;
using AIGame.UI;

namespace AIGame.Tests;

public class HudTextTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(7, "7")]
    [InlineData(350, "350")]
    [InlineData(-42, "-42")]
    public void TextBuffer_AppendsIntegers(int value, string expected)
    {
        var buffer = new TextBuffer();

        buffer.Append(value);

        Assert.Equal(expected, buffer.AsSpan().ToString());
    }

    [Theory]
    [InlineData(120f, "2:00")]
    [InlineData(65f, "1:05")]
    [InlineData(59.2f, "1:00")]
    [InlineData(0.4f, "0:01")]
    [InlineData(0f, "0:00")]
    public void TextBuffer_FormatsTimesAsMinutesSeconds_RoundedUp(float seconds, string expected)
    {
        var buffer = new TextBuffer();

        buffer.AppendTime(seconds);

        Assert.Equal(expected, buffer.AsSpan().ToString());
    }

    [Theory]
    [InlineData(5f, "5.0")]
    [InlineData(3.15f, "3.2")]
    [InlineData(0.01f, "0.1")]
    public void TextBuffer_FormatsTenths(float seconds, string expected)
    {
        var buffer = new TextBuffer();

        buffer.AppendTenths(seconds);

        Assert.Equal(expected, buffer.AsSpan().ToString());
    }

    [Fact]
    public void TextBuffer_ClearsAndCutsOffAtCapacity()
    {
        var buffer = new TextBuffer(4);

        buffer.Append("HP ").Append(1234);
        Assert.Equal("HP 1", buffer.AsSpan().ToString());

        buffer.Clear().Append("x3");
        Assert.Equal("x3", buffer.AsSpan().ToString());
    }

    [Theory]
    [InlineData("", 1, 0)]
    [InlineData("A", 1, 5)]
    [InlineData("AB", 1, 11)]
    [InlineData("AB", 2, 22)]
    public void BitmapFont_MeasuresGlyphsWithSpacing(string text, int scale, int expectedWidth)
    {
        Assert.Equal(expectedWidth, BitmapFont.MeasureString(text, scale).X);
        Assert.Equal(GameConfig.UI.GlyphHeight * scale, BitmapFont.MeasureString(text, scale).Y);
    }

    [Fact]
    public void TextTables_CoverEveryEnumValue()
    {
        Assert.Equal(Enum.GetValues<AIGame.Core.Enums.PhaseId>().Length, GameConfig.UI.PhaseNames.Length);
        Assert.Equal(Enum.GetValues<AIGame.Core.Enums.PhaseId>().Length, GameConfig.UI.PhaseClearedTexts.Length);
        Assert.Equal(GameConfig.Elements.Count, GameConfig.UI.ElementNames.Length);
        Assert.Equal(GameConfig.Elements.Count, GameConfig.UI.ElementPickupLabels.Length);
        Assert.Equal(GameConfig.PowerUps.TypeCount, GameConfig.UI.PowerUpNames.Length);
        Assert.Equal(GameConfig.PowerUps.TypeCount, GameConfig.UI.PowerUpPickupLabels.Length);
    }
}
