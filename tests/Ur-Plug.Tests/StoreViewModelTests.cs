using System.Net;
using System.Net.Http;
using System.Text;
using System.Windows.Media;
using Grpc.Core;
using Labs626.UrPlug.Catalog;
using Labs626.UrPlug.Host;
using Labs626.UrPlug.UI;
using Labs626.UrPlug.Words;

namespace Labs626.UrPlug.Tests;

public class StoreViewModelTests
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };

    private static string Base(string id) => $"https://example.test/{id}/";

    private static string Row(string id, string name, string version = "1.0.0", string? url = null, string? minHost = null)
    {
        var min = minHost is null ? "" : $$""","minHostVersion":"{{minHost}}" """.TrimEnd();
        return $$"""{"id":"{{id}}","name":"{{name}}","description":"About {{name}}.","publisher":"626Labs LLC","latestVersion":"{{version}}","installUrl":"{{url ?? Base(id)}}"{{min}} }""";
    }

    private static string Catalog(params string[] rows) => "[" + string.Join(",", rows) + "]";

    private static string ManifestFor(string id, params string[] caps) =>
        $$"""{"id":"{{id}}","capabilities":[{{string.Join(",", caps.Select(c => "\"" + c + "\""))}}]}""";

    /// <summary>A host, a routed stub and a view model. Anything not routed answers 404.</summary>
    private sealed class Rig
    {
        public FakeHost Host { get; } = new();
        public Dictionary<string, Func<HttpResponseMessage>> Routes { get; } = new();
        public StoreViewModel Model { get; }
        public HttpClient Http { get; }

        public Rig()
        {
            var handler = new StubHandler(request =>
            {
                return Routes.TryGetValue(request.RequestUri!.AbsoluteUri, out var make)
                    ? make()
                    : new HttpResponseMessage(HttpStatusCode.NotFound);
            });
            Handler = handler;
            Http = new HttpClient(handler);
            Model = new StoreViewModel(Host, Http, f => f(), _ => new DrawingImage());
        }

        public StubHandler Handler { get; }

        public void Catalog(string json) => Routes[CatalogReader.Url] = () => Ok(json);
        public void Manifest(string id, string json) => Routes[Base(id) + "manifest.json"] = () => Ok(json);
        public void Icon(string id) => Routes[Base(id) + "icon.png"] = () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Png),
        };

        private static HttpResponseMessage Ok(string json) => new(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(json)),
        };

        public Task Load() => Model.LoadAsync(CancellationToken.None);
    }

    private static Rig TwoPlugins(Action<Rig>? tweak = null)
    {
        var rig = new Rig();
        rig.Catalog(Catalog(Row("a.one", "RoRoRo Ur One", "0.2.0"), Row("b.two", "RoRoRo Ur Two", "")));
        rig.Manifest("a.one", ManifestFor("a.one", "host.commands.request-install"));
        rig.Manifest("b.two", ManifestFor("b.two", "host.queries.accounts", "future.thing"));
        tweak?.Invoke(rig);
        return rig;
    }

    // R1.5
    [Fact]
    public async Task A_catalog_that_cannot_be_read_shows_one_line_and_Try_again_and_no_cards()
    {
        var rig = new Rig(); // no route: the catalog answers 404
        await rig.Load();

        Assert.Empty(rig.Model.Cards);
        Assert.StartsWith("Couldn't read RoRoRo's catalog: ", rig.Model.StatusLine);
        Assert.EndsWith(".", rig.Model.StatusLine);
        Assert.True(rig.Model.ShowTryAgain);
    }

    [Fact]
    public async Task A_catalog_that_is_not_a_list_is_a_failure_line()
    {
        var rig = new Rig();
        rig.Catalog("""{"id":"a"}""");
        await rig.Load();

        Assert.Empty(rig.Model.Cards);
        Assert.True(rig.Model.ShowTryAgain);
        Assert.Contains("not a list", rig.Model.StatusLine);
    }

    [Fact]
    public async Task While_the_catalog_loads_the_line_says_so_and_Try_again_is_hidden()
    {
        var rig = new Rig();
        Assert.Equal("Reading RoRoRo's catalog.", rig.Model.StatusLine);
        Assert.False(rig.Model.ShowTryAgain);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Try_again_after_a_failure_reads_the_catalog_again_and_clears_the_failure()
    {
        var rig = new Rig();
        await rig.Load();
        Assert.True(rig.Model.ShowTryAgain);

        rig.Catalog(Catalog(Row("a.one", "RoRoRo Ur One")));
        rig.Manifest("a.one", ManifestFor("a.one"));
        await rig.Model.RefreshCommand.RunAsync();

        Assert.False(rig.Model.ShowTryAgain);
        Assert.Single(rig.Model.Cards);
    }

    // R1.3
    [Theory]
    [InlineData(1, " 1 row left out.")]
    [InlineData(2, " 2 rows left out.")]
    public async Task Skipped_rows_are_counted_in_the_line(int skipped, string tail)
    {
        var rig = new Rig();
        var bad = Enumerable.Repeat("""{"id":"x"}""", skipped);
        rig.Catalog(Catalog(bad.Prepend(Row("a.one", "RoRoRo Ur One")).ToArray()));
        rig.Manifest("a.one", ManifestFor("a.one"));
        await rig.Load();

        Assert.Single(rig.Model.Cards);
        Assert.EndsWith(tail, rig.Model.StatusLine);
        Assert.StartsWith("1 plugin. ", rig.Model.StatusLine);
    }

    // R1.4, R1.2
    [Fact]
    public async Task Cards_keep_the_catalogs_order_and_show_the_catalogs_words()
    {
        var rig = TwoPlugins();
        await rig.Load();

        Assert.Equal(new[] { "a.one", "b.two" }, rig.Model.Cards.Select(c => c.Id).ToArray());
        var one = rig.Model.Cards[0];
        Assert.Equal("RoRoRo Ur One", one.Name);
        Assert.Equal("626Labs LLC", one.Publisher);
        Assert.Equal("v0.2.0", one.VersionText);
        Assert.Equal("626Labs LLC \u00B7 v0.2.0", one.Byline);
        Assert.Equal("About RoRoRo Ur One.", one.Description);
        Assert.Equal("", rig.Model.Cards[1].VersionText);
        Assert.Equal("626Labs LLC", rig.Model.Cards[1].Byline);
        Assert.Equal("Install RoRoRo Ur One", one.InstallAutomationName);
    }

    [Fact]
    public async Task The_line_counts_plugins_and_says_install_asks_RoRoRo_first_when_connected()
    {
        var rig = TwoPlugins();
        await rig.Load();
        Assert.Equal("2 plugins. Install asks RoRoRo first.", rig.Model.StatusLine);
        Assert.False(rig.Model.ShowTryAgain);
    }

    // R2.2
    [Fact]
    public async Task Capabilities_show_in_RoRoRos_words_and_unknown_ids_keep_the_hosts_wording()
    {
        var rig = TwoPlugins();
        await rig.Load();

        var one = rig.Model.Cards[0];
        Assert.Equal(new[] { CapabilityWords.Display("host.commands.request-install") }, one.Capabilities.ToArray());
        Assert.Equal("", one.CapabilityState);
        var two = rig.Model.Cards[1];
        Assert.Equal(new[] { CapabilityWords.Display("host.queries.accounts"), "Unknown capability: future.thing" },
            two.Capabilities.ToArray());
    }

    // R2.3
    [Fact]
    public async Task A_manifest_that_cannot_be_read_says_so_and_Install_stays_on()
    {
        var rig = TwoPlugins(r => r.Routes.Remove(Base("a.one") + "manifest.json"));
        await rig.Load();

        var one = rig.Model.Cards[0];
        Assert.Equal("Couldn't read what it asks for. RoRoRo's consent sheet will show it.", one.CapabilityState);
        Assert.Empty(one.Capabilities);
        Assert.False(one.IdMismatch);
        Assert.True(one.InstallCommand.CanExecute(null));
    }

    [Fact]
    public async Task While_the_manifest_loads_the_card_says_it_is_reading()
    {
        var rig = TwoPlugins();
        var gate = new TaskCompletionSource<HttpResponseMessage>();
        var entered = new TaskCompletionSource();
        rig.Routes[Base("a.one") + "manifest.json"] = () =>
        {
            entered.TrySetResult();
            return gate.Task.GetAwaiter().GetResult();
        };

        var load = Task.Run(rig.Load);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("Reading what it asks for.", rig.Model.Cards[0].CapabilityState);

        gate.SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(ManifestFor("a.one"))),
        });
        await load.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotEqual("Reading what it asks for.", rig.Model.Cards[0].CapabilityState);
    }

    // R2.4
    [Fact]
    public async Task A_manifest_that_names_a_different_id_says_so_and_disables_Install()
    {
        var rig = TwoPlugins(r => r.Manifest("a.one", ManifestFor("someone.else", "host.queries.accounts")));
        await rig.Load();

        var one = rig.Model.Cards[0];
        Assert.True(one.IdMismatch);
        Assert.Equal("The plugin's manifest names a different id.", one.CapabilityState);
        Assert.Empty(one.Capabilities);
        Assert.False(one.InstallCommand.CanExecute(null));
        Assert.True(rig.Model.Cards[1].InstallCommand.CanExecute(null));
    }

    // R3.1, R3.2
    [Fact]
    public async Task A_png_icon_is_decoded_and_a_missing_one_leaves_the_letter_tile()
    {
        var rig = TwoPlugins(r => r.Icon("a.one"));
        await rig.Load();

        var one = rig.Model.Cards[0];
        Assert.NotNull(one.Icon);
        Assert.True(one.HasIcon);
        Assert.False(one.ShowLetterTile);

        var two = rig.Model.Cards[1];
        Assert.Null(two.Icon);
        Assert.False(two.HasIcon);
        Assert.True(two.ShowLetterTile);
        Assert.Equal("T", two.Letter);
        Assert.Equal("O", one.Letter);
    }

    [Fact]
    public async Task Bytes_that_are_not_a_png_leave_the_letter_tile()
    {
        var rig = TwoPlugins(r => r.Routes[Base("a.one") + "icon.png"] = () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes("<html>")),
        });
        await rig.Load();
        Assert.Null(rig.Model.Cards[0].Icon);
    }

    // R4.1
    [Fact]
    public async Task Install_passes_the_catalogs_install_url_text_unchanged()
    {
        const string text = "https://example.test/a.one/latest/download"; // no trailing slash on purpose
        var rig = new Rig();
        rig.Catalog(Catalog(Row("a.one", "RoRoRo Ur One", url: text)));
        rig.Manifest("a.one", ManifestFor("a.one"));
        rig.Routes[text + "/manifest.json"] = () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(ManifestFor("a.one"))),
        };
        await rig.Load();

        await rig.Model.Cards[0].InstallCommand.RunAsync();

        Assert.Equal(new[] { text }, rig.Host.Requests.ToArray());
    }

    // R4.2
    [Fact]
    public async Task While_one_request_is_open_every_Install_is_off_and_it_comes_back_after()
    {
        var rig = TwoPlugins();
        await rig.Load();
        rig.Host.Gate = new TaskCompletionSource<InstallAnswer>();
        rig.Host.Started = new TaskCompletionSource();
        var raised = 0;
        foreach (var card in rig.Model.Cards) card.InstallCommand.CanExecuteChanged += (_, _) => raised++;

        var open = rig.Model.Cards[0].InstallCommand.RunAsync();
        await rig.Host.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(rig.Model.RequestOpen);
        Assert.All(rig.Model.Cards, c => Assert.False(c.InstallCommand.CanExecute(null)));
        Assert.True(raised >= 2, "Every card is told its Install changed.");

        // A second click on another card does nothing while one is open.
        await rig.Model.Cards[1].InstallCommand.RunAsync();
        Assert.Single(rig.Host.Requests);

        rig.Host.Gate.SetResult(new InstallAnswer("installed", "", null));
        await open;

        Assert.False(rig.Model.RequestOpen);
        Assert.All(rig.Model.Cards, c => Assert.True(c.InstallCommand.CanExecute(null)));
    }

    // R4.3
    [Theory]
    [InlineData("installed", "", "Installed. Start it from RoRoRo's Plugins window.", true)]
    [InlineData("declined", "", "Not installed. You closed RoRoRo's consent sheet.", false)]
    [InlineData("already-installed", "", "Already installed. Updates come through RoRoRo's Plugins window.", false)]
    [InlineData("needs-newer-rororo", "", "Needs a newer RoRoRo. Update RoRoRo, then try again.", false)]
    [InlineData("failed", "disk full", "Not installed. RoRoRo said: disk full", false)]
    [InlineData("odd", "", "Not installed. RoRoRo answered \"odd\".", false)]
    public async Task Outcomes_show_on_the_card_that_was_clicked(string outcome, string detail, string text, bool success)
    {
        var rig = TwoPlugins();
        await rig.Load();
        rig.Host.Answer = new InstallAnswer(outcome, detail, null);

        await rig.Model.Cards[0].InstallCommand.RunAsync();

        Assert.Equal(text, rig.Model.Cards[0].Outcome);
        Assert.Equal(success, rig.Model.Cards[0].OutcomeIsSuccess);
        Assert.True(rig.Model.Cards[0].HasOutcome);
        Assert.Equal("", rig.Model.Cards[1].Outcome);
    }

    // R4.4
    [Fact]
    public async Task Before_any_click_no_card_says_anything_about_installed_state()
    {
        var rig = TwoPlugins(r => r.Icon("a.one"));
        await rig.Load();

        Assert.All(rig.Model.Cards, c =>
        {
            Assert.Equal("", c.Outcome);
            Assert.False(c.HasOutcome);
            Assert.False(c.OutcomeIsSuccess);
        });
        Assert.Empty(rig.Host.Requests);
        Assert.DoesNotContain("nstalled", rig.Model.StatusLine.Replace("Install asks", ""));
    }

    [Fact]
    public async Task A_new_click_clears_the_old_outcome_text()
    {
        var rig = TwoPlugins();
        await rig.Load();
        rig.Host.Answer = new InstallAnswer("declined", "", null);
        await rig.Model.Cards[0].InstallCommand.RunAsync();

        rig.Host.Gate = new TaskCompletionSource<InstallAnswer>();
        rig.Host.Started = new TaskCompletionSource();
        var open = rig.Model.Cards[0].InstallCommand.RunAsync();
        await rig.Host.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("", rig.Model.Cards[0].Outcome);

        rig.Host.Gate.SetResult(new InstallAnswer("installed", "", null));
        await open;
        Assert.StartsWith("Installed.", rig.Model.Cards[0].Outcome);
    }

    // R4.5
    [Theory]
    [InlineData(HostState.NotRunning)]
    [InlineData(HostState.Refused)]
    public async Task When_RoRoRo_is_not_connected_the_catalog_shows_Install_is_off_and_the_line_says_how(HostState state)
    {
        var rig = TwoPlugins();
        rig.Host.State = state;
        rig.Host.StateAfterConnect = state;
        await rig.Load();

        Assert.Equal(2, rig.Model.Cards.Count);
        Assert.All(rig.Model.Cards, c => Assert.False(c.InstallCommand.CanExecute(null)));
        Assert.Equal("2 plugins. Open Ur Plug from RoRoRo to install plugins.", rig.Model.StatusLine);
        Assert.False(rig.Model.ShowTryAgain);
    }

    // R4.6, R4.7
    [Theory]
    [InlineData(StatusCode.PermissionDenied, OutcomeText.NotAllowed)]
    [InlineData(StatusCode.FailedPrecondition, OutcomeText.NotAllowed)]
    [InlineData(StatusCode.Unavailable, OutcomeText.LostHost)]
    [InlineData(StatusCode.Cancelled, OutcomeText.LostHost)]
    [InlineData(StatusCode.Internal, OutcomeText.LostHost)]
    [InlineData(StatusCode.Unknown, OutcomeText.LostHost)]
    public async Task An_rpc_error_maps_to_the_cards_words(StatusCode code, string text)
    {
        var rig = TwoPlugins();
        await rig.Load();
        rig.Host.Answer = FakeHost.Rpc(code);

        await rig.Model.Cards[0].InstallCommand.RunAsync();

        Assert.Equal(text, rig.Model.Cards[0].Outcome);
        Assert.False(rig.Model.Cards[0].OutcomeIsSuccess);
    }

    [Fact]
    public async Task After_an_Unavailable_error_the_line_follows_the_hosts_new_state()
    {
        var rig = TwoPlugins();
        await rig.Load();
        Assert.Equal("2 plugins. Install asks RoRoRo first.", rig.Model.StatusLine);

        rig.Host.Answer = FakeHost.Rpc(StatusCode.Unavailable);
        // The real client sets NotRunning when the call comes back Unavailable.
        rig.Host.AfterInstall = () => rig.Host.State = HostState.NotRunning;
        await rig.Model.Cards[0].InstallCommand.RunAsync();

        Assert.Equal("2 plugins. Open Ur Plug from RoRoRo to install plugins.", rig.Model.StatusLine);
        Assert.All(rig.Model.Cards, c => Assert.False(c.InstallCommand.CanExecute(null)));
    }

    [Fact]
    public async Task Refresh_reads_the_catalog_again_and_reconnects_when_not_connected()
    {
        var rig = TwoPlugins();
        rig.Host.State = HostState.NotRunning;
        rig.Host.StateAfterConnect = HostState.NotRunning;
        await rig.Load();
        Assert.Equal(1, rig.Host.ConnectCalls);
        Assert.Contains("Open Ur Plug from RoRoRo", rig.Model.StatusLine);

        rig.Host.StateAfterConnect = HostState.Connected;
        var before = rig.Handler.Requests.Count(u => u.AbsoluteUri == CatalogReader.Url);
        await rig.Model.RefreshCommand.RunAsync();

        Assert.Equal(2, rig.Host.ConnectCalls);
        Assert.Equal(before + 1, rig.Handler.Requests.Count(u => u.AbsoluteUri == CatalogReader.Url));
        Assert.Equal("2 plugins. Install asks RoRoRo first.", rig.Model.StatusLine);
        Assert.Equal(2, rig.Model.Cards.Count);
        Assert.All(rig.Model.Cards, c => Assert.True(c.InstallCommand.CanExecute(null)));
    }

    [Fact]
    public async Task Refresh_does_not_reconnect_when_already_connected()
    {
        var rig = TwoPlugins();
        await rig.Load();
        await rig.Model.RefreshCommand.RunAsync();
        Assert.Equal(1, rig.Host.ConnectCalls);
    }

    [Fact]
    public async Task Manifests_and_icons_load_for_every_card_even_with_more_cards_than_slots()
    {
        var rig = new Rig();
        var ids = Enumerable.Range(1, 10).Select(i => "p.n" + i).ToArray();
        rig.Catalog(Catalog(ids.Select(i => Row(i, "RoRoRo Ur " + i)).ToArray()));
        foreach (var id in ids) rig.Manifest(id, ManifestFor(id, "host.queries.accounts"));
        await rig.Load();

        Assert.Equal(10, rig.Model.Cards.Count);
        Assert.All(rig.Model.Cards, c => Assert.Single(c.Capabilities));
        Assert.Equal("10 plugins. Install asks RoRoRo first.", rig.Model.StatusLine);
    }

    /// <summary>Answers each request after a short delay and records how many were open at once.</summary>
    private sealed class DelayedHandler : HttpMessageHandler
    {
        private int _open;
        public int MaxOpen { get; private set; }
        private readonly object _lock = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            lock (_lock) { _open++; MaxOpen = Math.Max(MaxOpen, _open); }
            try
            {
                await Task.Delay(30, ct);
                var path = request.RequestUri!.AbsoluteUri;
                var response = Answer(path);
                response.RequestMessage = request;
                return response;
            }
            finally
            {
                lock (_lock) _open--;
            }
        }

        private static HttpResponseMessage Answer(string path)
        {
            if (path == CatalogReader.Url)
            {
                var rows = Enumerable.Range(1, 12).Select(i => Row("p.n" + i, "RoRoRo Ur " + i));
                return Json(Catalog(rows.ToArray()));
            }
            if (path.EndsWith("/manifest.json"))
            {
                var id = path.Substring("https://example.test/".Length).Split('/')[0];
                return Json(ManifestFor(id));
            }
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage Json(string text) => new(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(text)),
        };
    }

    [Fact]
    public async Task At_most_four_cards_read_at_once()
    {
        var handler = new DelayedHandler();
        var model = new StoreViewModel(new FakeHost(), new HttpClient(handler), f => f(), _ => null);

        await model.LoadAsync(CancellationToken.None);

        Assert.Equal(12, model.Cards.Count);
        Assert.InRange(handler.MaxOpen, 2, 4);
    }

    private static async Task<Rig> Gated(string? hostVersion, string? minHost)
    {
        var rig = new Rig();
        rig.Host.HostVersion = hostVersion;
        rig.Catalog(Catalog(Row("a.one", "RoRoRo Ur One", "0.2.0", minHost: minHost)));
        rig.Manifest("a.one", ManifestFor("a.one", "host.commands.request-install"));
        await rig.Load();
        return rig;
    }

    [Fact]
    public async Task A_plugin_needing_a_newer_host_is_gated_with_the_line()
    {
        var rig = await Gated("1.45.0.0", "1.46.0.0");
        var card = rig.Model.Cards[0];
        Assert.Equal("Needs RoRoRo 1.46 or newer. You have 1.45.", card.NeedsNewerLine);
        Assert.True(card.HasNeedsNewer);
        Assert.False(card.CanInstall);
    }

    [Theory]
    [InlineData("1.45.0.0", "1.45.0.0")]
    [InlineData("1.45.0.0", "1.45")]
    [InlineData("1.45.0.0", "1.19.0")]
    [InlineData("1.45.0.0", null)]
    [InlineData("1.45.0.0", "soon")]
    [InlineData("1.45.0.0", "1.46.x")]
    [InlineData(null, "1.46.0.0")]
    [InlineData("1", "1.46.0.0")]
    [InlineData("dev", "1.46.0.0")]
    public async Task Equal_older_missing_or_unparsable_versions_gate_nothing(string? host, string? minHost)
    {
        var rig = await Gated(host, minHost);
        var card = rig.Model.Cards[0];
        Assert.Equal("", card.NeedsNewerLine);
        Assert.False(card.HasNeedsNewer);
        Assert.True(card.CanInstall);
    }

    [Fact]
    public async Task The_gate_lifts_after_a_reconnect_to_a_newer_host()
    {
        var rig = await Gated("1.45.0.0", "1.46.0.0");
        Assert.True(rig.Model.Cards[0].HasNeedsNewer);

        rig.Host.State = HostState.NotRunning;
        rig.Host.VersionAfterConnect = "1.46.0.0";
        await rig.Model.RefreshCommand.RunAsync();

        var card = rig.Model.Cards[0];
        Assert.False(card.HasNeedsNewer);
        Assert.True(card.CanInstall);
    }

    [Fact]
    public async Task A_host_that_is_not_connected_gates_nothing()
    {
        var rig = await Gated("1.45.0.0", "1.46.0.0");
        rig.Host.State = HostState.NotRunning;
        rig.Host.StateAfterConnect = HostState.NotRunning;
        await rig.Model.RefreshCommand.RunAsync();
        Assert.False(rig.Model.Cards[0].HasNeedsNewer);
    }
}
