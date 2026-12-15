using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Labs626.UrPlug.Words;

namespace Labs626.UrPlug.Tests.HostIntegration;

/// <summary>
/// Holds CapabilityWords to RoRoRo's own resx. Needs the ROROROblox checkout: ROROROBLOX_DIR, or the
/// sibling folder next to the one holding Ur-Plug.csproj. A missing checkout fails; it never skips.
/// </summary>
public class CapabilityWordsParityTests
{
    private static string FindRoRoRo()
    {
        var env = Environment.GetEnvironmentVariable("ROROROBLOX_DIR");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env)) return env;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Ur-Plug.csproj"))) dir = dir.Parent;
        var sibling = dir?.Parent is null ? null : Path.GetFullPath(Path.Combine(dir.FullName, "..", "ROROROblox"));
        if (sibling is not null && Directory.Exists(sibling)) return sibling;

        throw new Xunit.Sdk.XunitException(
            "RoRoRo's checkout was not found. Looked in: (1) the ROROROBLOX_DIR environment variable"
            + $" ({(string.IsNullOrWhiteSpace(env) ? "not set" : env + " does not exist")}), and"
            + $" (2) the folder named ROROROblox beside the one holding Ur-Plug.csproj ({sibling ?? "Ur-Plug.csproj not found above " + AppContext.BaseDirectory}).");
    }

    [Fact]
    public void The_table_equals_RoRoRos_resx()
    {
        var root = FindRoRoRo();
        var app = Path.Combine(root, "src", "ROROROblox.App");

        var resx = XDocument.Load(Path.Combine(app, "Properties", "Strings.resx"))
            .Descendants("data")
            .Where(d => ((string?)d.Attribute("name"))?.StartsWith("Plugin_Cap_", StringComparison.Ordinal) == true)
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

        var source = File.ReadAllText(Path.Combine(app, "Plugins", "PluginCapability.cs"));
        var consts = Regex.Matches(source, "const string (\\w+) = \"([^\"]+)\"")
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        var idToKey = Regex.Matches(source, "\\[(\\w+)\\] = \"(Plugin_Cap_\\w+)\"")
            .ToDictionary(m => consts[m.Groups[1].Value], m => m.Groups[2].Value);

        Assert.Equal(idToKey.Keys.OrderBy(x => x, StringComparer.Ordinal), CapabilityWords.Ids.OrderBy(x => x, StringComparer.Ordinal));
        foreach (var (id, key) in idToKey)
            Assert.Equal(resx[key], CapabilityWords.Display(id));

        Assert.Equal(resx["Plugin_Cap_Unknown"].Replace("{0}", "host.nope"), CapabilityWords.Display("host.nope"));
    }
}
