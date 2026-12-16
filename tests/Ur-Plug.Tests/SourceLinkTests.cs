using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.UI;

namespace Labs626.UrPlug.Tests;

public class SourceLinkTests
{
    private sealed class FakeOpener : ILinkOpener
    {
        public List<Uri> Opened { get; } = new();
        public void Open(Uri url) => Opened.Add(url);
    }

    private static CatalogEntry Entry(string url) =>
        new("a.one", "RoRoRo Ur One", "About.", "626Labs LLC", "1.0.0", new Uri(url), url, null);

    [Theory]
    [InlineData("https://github.com/626labs/ur-one/releases/latest/download/", "https://github.com/626labs/ur-one")]
    [InlineData("https://GitHub.com/a.b/c_d-e/releases/download/v1.0/", "https://github.com/a.b/c_d-e")]
    [InlineData("https://github.com/o/r/releases", "https://github.com/o/r")]
    public void A_github_releases_link_gives_the_repo_page(string install, string expected)
        => Assert.Equal(expected, GitHubRepoLink.RepoUrl(new Uri(install))!.AbsoluteUri);

    [Theory]
    [InlineData("http://github.com/o/r/releases/latest/")]
    [InlineData("https://example.test/o/r/releases/latest/")]
    [InlineData("https://github.com.evil.com/o/r/releases/latest/")]
    [InlineData("https://evil.com@github.com/o/r/releases/latest/")]
    [InlineData("https://github.com@evil.com/o/r/releases/latest/")]
    [InlineData("https://github.com:8443/o/r/releases/latest/")]
    [InlineData("https://github.com/o/r/")]
    [InlineData("https://github.com/o/r")]
    [InlineData("https://github.com/o")]
    [InlineData("https://github.com/o/r/issues/latest")]
    [InlineData("https://github.com/o/r/x/releases/latest")]
    [InlineData("https://github.com/o%20x/r/releases/latest")]
    [InlineData("https://github.com/o/r%2Fx/releases/latest")]
    [InlineData("https://github.com/o/r$/releases/latest")]
    [InlineData("https://github.com/../r/releases/latest")]
    [InlineData("https://github.com/o/r/releases/latest?x=1")]
    [InlineData("https://github.com/o/r/releases/latest?")]
    public void Anything_else_gives_no_link(string install)
        => Assert.Null(GitHubRepoLink.RepoUrl(new Uri(install)));

    [Fact]
    public void A_fragment_is_refused_too()
        => Assert.Null(GitHubRepoLink.RepoUrl(new Uri("https://github.com/o/r/releases/latest#top")));

    [Fact]
    public void The_command_opens_exactly_the_derived_address()
    {
        var opener = new FakeOpener();
        var card = new CardViewModel(Entry("https://github.com/626labs/ur-one/releases/latest/download/"),
            _ => Task.CompletedTask, _ => true, opener);

        Assert.True(card.HasSource);
        Assert.Equal("Source for RoRoRo Ur One", card.SourceAutomationName);
        Assert.True(card.OpenSourceCommand.CanExecute(null));
        card.OpenSourceCommand.Execute(null);

        Assert.Equal("https://github.com/626labs/ur-one", Assert.Single(opener.Opened).AbsoluteUri);
    }

    [Fact]
    public void No_derived_address_means_no_link_and_nothing_opens()
    {
        var opener = new FakeOpener();
        var card = new CardViewModel(Entry("https://example.test/a.one/"), _ => Task.CompletedTask, _ => true, opener);

        Assert.False(card.HasSource);
        Assert.Null(card.SourceUrl);
        Assert.False(card.OpenSourceCommand.CanExecute(null));
        card.OpenSourceCommand.Execute(null);
        Assert.Empty(opener.Opened);
    }

    [Fact]
    public void Without_an_opener_there_is_no_link()
    {
        var card = new CardViewModel(Entry("https://github.com/o/r/releases/latest/"), _ => Task.CompletedTask, _ => true);
        Assert.False(card.HasSource);
    }

    [Theory]
    [InlineData("https://github.com/626labs/ur-one", true)]
    [InlineData("https://GitHub.com/a.b/c_d-e", true)]
    [InlineData("https://github.com/o/r/releases/latest/download/plugin.zip", false)]
    [InlineData("https://github.com/o", false)]
    [InlineData("https://github.com/o/r?x=1", false)]
    [InlineData("https://github.com/o/r#top", false)]
    [InlineData("https://evil.com@github.com/o/r", false)]
    [InlineData("https://github.com:8443/o/r", false)]
    [InlineData("http://github.com/o/r", false)]
    [InlineData("https://github.com.evil.com/o/r", false)]
    [InlineData("file:///C:/Windows/System32/cmd.exe", false)]
    public void The_system_opener_accepts_only_a_repo_page(string url, bool expected)
        => Assert.Equal(expected, GitHubRepoLink.IsRepoPage(new Uri(url)));
}
