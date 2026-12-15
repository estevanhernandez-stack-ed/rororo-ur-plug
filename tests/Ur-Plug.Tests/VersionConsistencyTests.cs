using System.IO;
using System.Text.Json;
using Labs626.UrPlug;

namespace Labs626.UrPlug.Tests;

public class VersionConsistencyTests
{
    [Fact]
    public void Manifest_version_matches_the_assembly()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "manifest.json");
        var manifest = JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("version").GetString();
        var v = typeof(App).Assembly.GetName().Version!;
        Assert.Equal($"{v.Major}.{v.Minor}.{v.Build}", manifest);
    }
}
