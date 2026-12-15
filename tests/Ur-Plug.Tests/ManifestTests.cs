using System.IO;
using System.Text.Json;
using Labs626.UrPlug;

namespace Labs626.UrPlug.Tests;

public class ManifestTests
{
    private static JsonElement Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "manifest.json");
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.Clone();
    }

    [Fact]
    public void Id_and_name_are_fixed()
    {
        var m = Load();
        Assert.Equal("626labs.ur-plug", m.GetProperty("id").GetString());
        Assert.Equal("RoRoRo Ur Plug", m.GetProperty("name").GetString());
    }

    [Fact]
    public void Capabilities_are_exactly_request_install()
    {
        var caps = Load().GetProperty("capabilities").EnumerateArray().Select(c => c.GetString()).ToArray();
        Assert.Equal(new[] { "host.commands.request-install" }, caps);
    }

    [Fact]
    public void Host_and_contract_versions_are_pinned()
    {
        var m = Load();
        Assert.Equal("1.45.0.0", m.GetProperty("minHostVersion").GetString());
        Assert.Equal("1.0", m.GetProperty("contractVersion").GetString());
    }

    [Fact]
    public void Autostart_is_off_and_icon_is_named()
    {
        var m = Load();
        Assert.Equal("off", m.GetProperty("autostartDefault").GetString());
        Assert.Equal("icon.png", m.GetProperty("icon").GetString());
    }

    [Fact]
    public void Entrypoint_is_the_assembly_exe()
    {
        var expected = typeof(App).Assembly.GetName().Name + ".exe";
        Assert.Equal(expected, Load().GetProperty("entrypoint").GetString());
    }
}
