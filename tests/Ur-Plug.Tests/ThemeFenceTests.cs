using System.IO;
using System.Text.RegularExpressions;

namespace Labs626.UrPlug.Tests;

/// <summary>
/// Ur Plug paints in RoRoRo's theme, so a colour written into a window stays put when the user
/// switches theme. Brushes in XAML are DynamicResource only, and no colour literal sits in a brush slot.
/// </summary>
public partial class ThemeFenceTests
{
    [GeneratedRegex(@"\{StaticResource\s+\w*Brush\s*\}")]
    private static partial Regex StaticBrush();

    [GeneratedRegex(@"\b(?:Background|Foreground|BorderBrush)\s*=\s*""\s*#[0-9A-Fa-f]{3,8}\s*""")]
    private static partial Regex HexInBrushSlot();

    private static IEnumerable<string> XamlFiles()
    {
        var files = Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), "*.xaml", SearchOption.AllDirectories).ToList();
        Assert.NotEmpty(files);
        return files;
    }

    [Fact]
    public void NoBrushIsReferencedWithStaticResource()
    {
        var offenders = XamlFiles()
            .SelectMany(f => StaticBrush().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.True(offenders.Count == 0, $"Use DynamicResource so a theme change reaches it: {string.Join(", ", offenders)}.");
    }

    [Fact]
    public void NoBackgroundForegroundOrBorderBrushIsAHexLiteral()
    {
        var offenders = XamlFiles()
            .SelectMany(f => HexInBrushSlot().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.True(offenders.Count == 0, $"These set a colour of their own: {string.Join(", ", offenders)}.");
    }

    [Theory]
    [InlineData("<TextBlock Foreground=\"{StaticResource CyanBrush}\"/>", true, false)]
    [InlineData("<Border Background=\"#0F1F31\"/>", false, true)]
    [InlineData("<Border Background=\"{DynamicResource BgBrush}\"/>", false, false)]
    public void TheFenceCatchesTheShapesItGuards(string xaml, bool staticHit, bool hexHit)
    {
        Assert.Equal(staticHit, StaticBrush().IsMatch(xaml));
        Assert.Equal(hexHit, HexInBrushSlot().IsMatch(xaml));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Ur-Plug.csproj"))) dir = dir.Parent;
        Assert.False(dir is null, "Could not locate Ur-Plug.csproj above the test assembly.");
        return dir!.FullName;
    }
}
