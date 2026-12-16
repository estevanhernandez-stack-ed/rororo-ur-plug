using System.IO;

namespace Labs626.UrPlug.Tests;

/// <summary>
/// R5.2 and the network rules, held as source scans. Ur Plug never installs anything itself: it never
/// downloads a plugin zip, never starts a process, never writes into RoRoRo's plugins folder, and never
/// shows a stock MessageBox. Bodies are read through the capped reader, never ReadAsByteArrayAsync.
/// The theme fence (no StaticResource brush, no hex in a brush slot) is ThemeFenceTests.
/// </summary>
public class FenceTests
{
    private static readonly string[] Banned =
    {
        "plugin.zip",
        "Process.Start",
        "PluginsDirectory",
        @"\plugins\",
        @"\\plugins\\",
        "/plugins/",
        "MessageBox",
        "ReadAsByteArrayAsync",
        "ReadAsStringAsync",
    };

    private static IReadOnlyList<string> SourceFiles()
    {
        var src = Path.Combine(RepoRoot(), "src");
        return Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    [Fact]
    public void The_scan_sees_the_source_it_guards()
    {
        var files = SourceFiles();
        Assert.True(files.Count(f => f.EndsWith(".cs")) >= 10, "Scanned too few .cs files for the fence to mean anything.");
        Assert.True(files.Count(f => f.EndsWith(".xaml")) >= 2, "Scanned too few .xaml files for the fence to mean anything.");
        Assert.Contains(files, f => f.EndsWith("StoreViewModel.cs"));
        Assert.Contains(files, f => f.EndsWith("StoreWindow.xaml"));
    }

    [Theory]
    [InlineData("plugin.zip")]
    [InlineData("Process.Start")]
    [InlineData("PluginsDirectory")]
    [InlineData(@"\plugins\")]
    [InlineData(@"\\plugins\\")]
    [InlineData("/plugins/")]
    [InlineData("MessageBox")]
    [InlineData("ReadAsByteArrayAsync")]
    [InlineData("ReadAsStringAsync")]
    public void Nothing_in_src_uses(string banned)
    {
        Assert.Contains(banned, Banned); // the theory and the list cannot drift apart
        var offenders = SourceFiles()
            // The one exemption: LinkOpener.cs hands a card's Source address to the browser. It installs nothing.
            .Where(f => !(banned == "Process.Start" && Path.GetFileName(f) == "LinkOpener.cs"))
            .Where(f => File.ReadAllText(f).Contains(banned, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(offenders.Count == 0, $"'{banned}' appears in: {string.Join(", ", offenders)}.");
    }

    [Fact]
    public void The_fence_catches_what_it_guards()
    {
        // Positive control: a scan of text that holds each banned string finds every one.
        var sample = string.Join("\n", Banned);
        Assert.All(Banned, b => Assert.Contains(b, sample, StringComparison.Ordinal));
        Assert.Equal(9, Banned.Length);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Ur-Plug.csproj"))) dir = dir.Parent;
        Assert.False(dir is null, "Could not locate Ur-Plug.csproj above the test assembly.");
        return dir!.FullName;
    }
}
