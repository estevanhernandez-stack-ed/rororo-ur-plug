using Labs626.UrPlug.Words;

namespace Labs626.UrPlug.Tests;

public class CapabilityWordsTests
{
    [Fact]
    public void Has_22_ids() => Assert.Equal(22, CapabilityWords.Ids.Count);

    [Fact]
    public void Every_known_id_has_real_text()
    {
        foreach (var id in CapabilityWords.Ids)
        {
            var text = CapabilityWords.Display(id);
            Assert.False(string.IsNullOrWhiteSpace(text), id);
            Assert.False(text.StartsWith("Unknown", StringComparison.Ordinal), id);
        }
    }

    [Theory]
    [InlineData("host.nope", "Unknown capability: host.nope")]
    [InlineData("", "Unknown capability: ")]
    [InlineData(null, "Unknown capability: ")]
    public void Unknown_id_wording(string? id, string expected) =>
        Assert.Equal(expected, CapabilityWords.Display(id));

    [Fact]
    public void Request_install_text() =>
        Assert.Equal(
            "Ask RoRoRo to install other plugins. RoRoRo shows you its own consent sheet for each one, and nothing installs without your click.",
            CapabilityWords.Display("host.commands.request-install"));
}
