using System;
using System.Numerics;
using Xunit;

namespace AetherVoice;

public sealed class GameThemePaletteTests
{
    [Theory]
    [InlineData(0, 255, 255, 255)]
    [InlineData(1, 76, 52, 47)]
    [InlineData(2, 255, 255, 255)]
    [InlineData(3, 255, 255, 255)]
    [InlineData(4, 0, 0, 0)]
    [InlineData(5, 255, 255, 255)]
    [InlineData(6, 255, 255, 255)]
    [InlineData(7, 76, 40, 76)]
    public void TextRemainsReadableAcrossGameThemes(byte theme, int r, int g, int b)
    {
        var text = new Vector4(r / 255f, g / 255f, b / 255f, 1);
        var palette = GameThemePalette.Create(theme, text);
        Assert.Equal(text, palette.Text);
        Assert.True(Contrast(text, palette.Background) >= 4.5);
        Assert.True(Contrast(text, palette.Surface) >= 4.5);
        Assert.True(Contrast(text, palette.Highlight) >= 4.5);
    }

    [Fact]
    public void UnknownThemeIsNotSilentlyMapped() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => GameThemePalette.Create(8, Vector4.One));

    private static double Contrast(Vector4 first, Vector4 second)
    {
        static double Channel(float value) =>
            value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        static double Luminance(Vector4 color) =>
            0.2126 * Channel(color.X) + 0.7152 * Channel(color.Y) + 0.0722 * Channel(color.Z);
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }
}
