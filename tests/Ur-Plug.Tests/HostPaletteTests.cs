using Labs626.UrPlug.Theming;
using ROROROblox.PluginContract;

namespace Labs626.UrPlug.Tests;

public class HostPaletteTests
{
    private static ThemePalette Midnight() => new()
    {
        Bg = "#0A1320", Cyan = "#3fb8d9", Magenta = "#C0407E", White = "#E6EDF5", MutedText = "#6F7E92",
        Divider = "#162232", RowBg = "#0F1B2B", InteractiveEdge = "#5A6B80",
    };

    [Fact]
    public void MergeUppercasesAndMapsInteractiveEdgeToEdge()
    {
        var palette = HostPalette.Brand.Merge(Midnight());

        Assert.Equal("#3FB8D9", palette.Cyan);
        Assert.Equal("#5A6B80", palette.Edge);
        Assert.Equal("#0A1320", palette.Bg);
        Assert.Equal("#6F7E92", palette.MutedText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a colour")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    [InlineData("0F1F31")]
    public void MergeKeepsTheCurrentSlotForAnythingButRrggbb(string bad)
    {
        var incoming = Midnight();
        incoming.Cyan = bad;
        incoming.InteractiveEdge = bad;

        var palette = HostPalette.Brand.Merge(incoming);

        Assert.Equal(HostPalette.Brand.Cyan, palette.Cyan);
        Assert.Equal(HostPalette.Brand.Edge, palette.Edge);
        Assert.Equal("#0A1320", palette.Bg);
    }

    [Fact]
    public void BrandIsDarkAndAWhiteBackgroundIsNot()
    {
        Assert.True(HostPalette.Brand.IsDark);
        Assert.False((HostPalette.Brand with { Bg = "#FFFFFF" }).IsDark);
    }

    [Fact]
    public void RowHoverIsABlendOfRowBgTowardWhite()
    {
        var palette = HostPalette.Brand with { RowBg = "#000000", White = "#FFFFFF" };

        // 4% of the way from black to white: 255 * 0.04 = 10.2, rounded to 10 (0A).
        Assert.Equal("#0A0A0A", palette.RowHover);
        Assert.NotEqual(HostPalette.Brand.RowBg, HostPalette.Brand.RowHover);
    }

    [Fact]
    public void ATitleBarColourIsWindowsByteOrder()
    {
        Assert.Equal(0x00311F0Fu, HostPalette.ToColorRef("#0F1F31"));
    }
}
