using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Net;
using Xunit.Abstractions;

namespace Labs626.UrPlug.Tests;

/// <summary>Opt-in: reads the real catalog and manifests only when URPLUG_LIVE_NETWORK=1.</summary>
public class LiveCatalogTests
{
    private readonly ITestOutputHelper _out;
    public LiveCatalogTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public async Task The_real_catalog_and_manifests_agree()
    {
        if (Environment.GetEnvironmentVariable("URPLUG_LIVE_NETWORK") != "1")
        {
            _out.WriteLine("Did not run: set URPLUG_LIVE_NETWORK=1 to read the real catalog.");
            return;
        }

        using var handler = UrPlugHttp.CreateHandler();
        using var http = UrPlugHttp.CreateClient(handler);
        var read = await CatalogReader.FetchAsync(http, CancellationToken.None);
        Assert.NotEmpty(read.Entries);
        foreach (var entry in read.Entries)
        {
            var manifest = await ManifestReader.FetchAsync(http, entry.InstallUrl, CancellationToken.None);
            Assert.Equal(entry.Id, manifest.Id);
        }
    }
}
