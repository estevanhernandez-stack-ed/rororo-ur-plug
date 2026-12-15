using System.Windows;
using System.Windows.Media;
using Labs626.UrPlug.Theming;

namespace Labs626.UrPlug.Tests;

public class ThemeServiceTests
{
    private static readonly HostPalette Sample = new(
        Bg: "#0A1320", Cyan: "#3FB8D9", Magenta: "#C0407E", White: "#E6EDF5", MutedText: "#6F7E92",
        Divider: "#162232", RowBg: "#0F1B2B", Edge: "#5A6B80");

    private static Color Of(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    [Fact]
    public void EveryKeyHoldsAFrozenBrushOfTheRightColour()
    {
        var resources = new ResourceDictionary();

        ThemeService.ApplyTo(resources, Sample);

        var expected = new Dictionary<string, string>
        {
            ["BgBrush"] = Sample.Bg, ["CyanBrush"] = Sample.Cyan, ["MagentaBrush"] = Sample.Magenta,
            ["WhiteBrush"] = Sample.White, ["MutedBrush"] = Sample.MutedText, ["DividerBrush"] = Sample.Divider,
            ["RowBgBrush"] = Sample.RowBg, ["RowHoverBrush"] = Sample.RowHover, ["EdgeBrush"] = Sample.Edge,
        };
        // The lettered tile's gradient reads these two plain colours (a GradientStop cannot take a brush).
        Assert.Equal(expected.Count + 2, resources.Count);
        Assert.Equal(Of(Sample.Cyan), Assert.IsType<Color>(resources["CyanColor"]));
        Assert.Equal(Of(Sample.Magenta), Assert.IsType<Color>(resources["MagentaColor"]));
        foreach (var (key, hex) in expected)
        {
            var brush = Assert.IsType<SolidColorBrush>(resources[key]);
            Assert.True(brush.IsFrozen, key);
            Assert.Equal(Of(hex), brush.Color);
        }
    }

    [Fact]
    public void ApplyingTwiceReplacesTheBrushInsteadOfMutatingIt()
    {
        var resources = new ResourceDictionary();
        ThemeService.ApplyTo(resources, HostPalette.Brand);
        var first = (SolidColorBrush)resources["BgBrush"];

        ThemeService.ApplyTo(resources, Sample);
        var second = (SolidColorBrush)resources["BgBrush"];

        Assert.NotSame(first, second);
        Assert.Equal(Of(HostPalette.Brand.Bg), first.Color);
        Assert.Equal(Of(Sample.Bg), second.Color);
    }

    [Fact]
    public void ApplyingTheSamePaletteTwiceStillPutsInANewInstance()
    {
        var resources = new ResourceDictionary();
        ThemeService.ApplyTo(resources, Sample);
        var first = resources["CyanBrush"];

        ThemeService.ApplyTo(resources, Sample);

        Assert.NotSame(first, resources["CyanBrush"]);
    }
}
