using Grpc.Core;
using Labs626.UrPlug.Host;
using ROROROblox.PluginContract;

namespace Labs626.UrPlug.Tests;

public class HostClientTests
{
    private sealed record Seen(string Method, CallOptions Options, object? Request = null);

    private sealed class FakeInvoker : CallInvoker
    {
        public List<Seen> Calls { get; } = [];
        public Func<string, object?> Unary { get; set; } = _ => throw new InvalidOperationException("unset");
        public List<ThemePalette> Stream { get; } = [];
        public Exception? StreamError { get; set; }

        public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
            Method<TRequest, TResponse> method, string? host, CallOptions options, TRequest request)
        {
            Calls.Add(new Seen(method.Name, options, (request as InstallRequest)?.Url));
            var r = Unary(method.Name);
            if (r is Exception ex) throw ex;
            return new AsyncUnaryCall<TResponse>(Task.FromResult((TResponse)r!),
                Task.FromResult(new Metadata()), () => Status.DefaultSuccess, () => new Metadata(), () => { });
        }

        public override AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TRequest, TResponse>(
            Method<TRequest, TResponse> method, string? host, CallOptions options, TRequest request)
        {
            Calls.Add(new Seen(method.Name, options, (request as InstallRequest)?.Url));
            var reader = new Reader<TResponse>(Stream.Cast<TResponse>().ToList(), StreamError);
            return new AsyncServerStreamingCall<TResponse>(reader, Task.FromResult(new Metadata()),
                () => Status.DefaultSuccess, () => new Metadata(), () => { });
        }

        public override TResponse BlockingUnaryCall<TRequest, TResponse>(
            Method<TRequest, TResponse> method, string? host, CallOptions options, TRequest request) => throw new NotSupportedException();
        public override AsyncClientStreamingCall<TRequest, TResponse> AsyncClientStreamingCall<TRequest, TResponse>(
            Method<TRequest, TResponse> method, string? host, CallOptions options) => throw new NotSupportedException();
        public override AsyncDuplexStreamingCall<TRequest, TResponse> AsyncDuplexStreamingCall<TRequest, TResponse>(
            Method<TRequest, TResponse> method, string? host, CallOptions options) => throw new NotSupportedException();
    }

    private sealed class Reader<T>(List<T> items, Exception? error) : IAsyncStreamReader<T>
    {
        private int _i = -1;
        public T Current => items[_i];
        public Task<bool> MoveNext(CancellationToken ct)
        {
            if (++_i < items.Count) return Task.FromResult(true);
            if (error is not null) throw error;
            return Task.FromResult(false);
        }
    }

    private static ThemePalette Palette(string name) => new() { Bg = name };

    private static (HostClient Client, FakeInvoker Fake) Make(Func<string, object?>? unary = null)
    {
        var fake = new FakeInvoker
        {
            Unary = unary ?? (m => m switch
            {
                "Handshake" => new HandshakeResponse { Accepted = true, HostVersion = "1.45.0.0" },
                "GetTheme" => Palette("initial"),
                "RequestInstall" => new InstallResult { Outcome = "installed", Detail = "" },
                _ => throw new InvalidOperationException(m),
            }),
        };
        return (new HostClient("626labs.ur-plug", () => fake), fake);
    }

    private static RpcException Rpc(StatusCode code) => new(new Status(code, "x"));

    [Fact]
    public void Pipe_name() => Assert.Equal("rororo-plugin-host", HostClient.PipeName);

    [Fact]
    public async Task Header_on_every_call()
    {
        var (c, fake) = Make();
        fake.Stream.Add(Palette("s"));
        await c.ConnectAsync(CancellationToken.None);
        await c.RequestInstallAsync("https://x/y/", CancellationToken.None);
        await c.DisposeAsync();

        var names = fake.Calls.Select(x => x.Method).ToList();
        Assert.Contains("Handshake", names);
        Assert.Contains("GetTheme", names);
        Assert.Contains("SubscribeThemeChanged", names);
        Assert.Contains("RequestInstall", names);
        foreach (var call in fake.Calls)
        {
            var h = call.Options.Headers;
            Assert.NotNull(h);
            Assert.Equal("626labs.ur-plug", h!.GetValue("x-plugin-id"));
        }
    }

    [Fact]
    public async Task Accepted_connects()
    {
        var (c, _) = Make();
        await c.ConnectAsync(CancellationToken.None);
        Assert.Equal(HostState.Connected, c.State);
        Assert.Equal("1.45.0.0", c.HostVersion);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task Handshake_sends_id_and_version_with_deadline()
    {
        var (c, fake) = Make();
        await c.ConnectAsync(CancellationToken.None);
        Assert.NotNull(fake.Calls.First(x => x.Method == "Handshake").Options.Deadline);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task Refused_keeps_reason()
    {
        var (c, _) = Make(_ => new HandshakeResponse { Accepted = false, RejectReason = "contract mismatch" });
        await c.ConnectAsync(CancellationToken.None);
        Assert.Equal(HostState.Refused, c.State);
        Assert.Equal("contract mismatch", c.RefuseReason);
    }

    [Fact]
    public async Task Invoker_throwing_is_not_running()
    {
        var (c, _) = Make(_ => Rpc(StatusCode.Unavailable));
        await c.ConnectAsync(CancellationToken.None);
        Assert.Equal(HostState.NotRunning, c.State);
    }

    [Fact]
    public async Task Cancelled_connect_propagates()
    {
        var (c, _) = Make(_ => new OperationCanceledException());
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => c.ConnectAsync(cts.Token));
    }

    [Fact]
    public async Task GetTheme_palette_raised()
    {
        var (c, _) = Make();
        var seen = new List<string>();
        c.ThemeChanged += p => { lock (seen) seen.Add(p.Bg); };
        await c.ConnectAsync(CancellationToken.None);
        await c.DisposeAsync();
        Assert.Contains("initial", seen);
    }

    [Fact]
    public async Task GetTheme_rpc_error_keeps_connected()
    {
        var (c, _) = Make(m => m switch
        {
            "Handshake" => new HandshakeResponse { Accepted = true, HostVersion = "1" },
            _ => Rpc(StatusCode.Internal),
        });
        await c.ConnectAsync(CancellationToken.None);
        Assert.Equal(HostState.Connected, c.State);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task Stream_palettes_raised()
    {
        var (c, fake) = Make();
        fake.Stream.Add(Palette("a"));
        fake.Stream.Add(Palette("b"));
        var seen = new List<string>();
        c.ThemeChanged += p => { lock (seen) seen.Add(p.Bg); };
        await c.ConnectAsync(CancellationToken.None);
        for (var i = 0; i < 100; i++) { lock (seen) { if (seen.Count >= 3) break; } await Task.Delay(20); }
        await c.DisposeAsync();
        Assert.Equal(["initial", "a", "b"], seen);
    }

    [Fact]
    public async Task Stream_error_ends_quietly()
    {
        var (c, fake) = Make();
        fake.StreamError = Rpc(StatusCode.Unavailable);
        await c.ConnectAsync(CancellationToken.None);
        await c.DisposeAsync();
        Assert.Equal(HostState.Connected, c.State);
    }

    [Fact]
    public async Task RequestInstall_has_no_deadline_and_passes_url()
    {
        var (c, fake) = Make();
        await c.ConnectAsync(CancellationToken.None);
        using var cts = new CancellationTokenSource();
        await c.RequestInstallAsync("https://example.com/p", cts.Token);
        var call = fake.Calls.Single(x => x.Method == "RequestInstall");
        Assert.Null(call.Options.Deadline);
        Assert.Equal(cts.Token, call.Options.CancellationToken);
        Assert.Equal("https://example.com/p", call.Request);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task Outcome_and_detail_pass_through()
    {
        var (c, _) = Make(m => m switch
        {
            "Handshake" => new HandshakeResponse { Accepted = true, HostVersion = "1" },
            "GetTheme" => Palette("p"),
            _ => new InstallResult { Outcome = "failed", Detail = "disk full" },
        });
        await c.ConnectAsync(CancellationToken.None);
        var a = await c.RequestInstallAsync("https://x/", CancellationToken.None);
        Assert.Equal(new InstallAnswer("failed", "disk full", null), a);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task PermissionDenied_is_an_answer_and_stays_connected()
    {
        var (c, _) = Make(m => m switch
        {
            "Handshake" => new HandshakeResponse { Accepted = true, HostVersion = "1" },
            "GetTheme" => Palette("p"),
            _ => Rpc(StatusCode.PermissionDenied),
        });
        await c.ConnectAsync(CancellationToken.None);
        var a = await c.RequestInstallAsync("https://x/", CancellationToken.None);
        Assert.Equal(new InstallAnswer(null, "", StatusCode.PermissionDenied), a);
        Assert.Equal(HostState.Connected, c.State);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task Unavailable_sets_not_running()
    {
        var (c, _) = Make(m => m switch
        {
            "Handshake" => new HandshakeResponse { Accepted = true, HostVersion = "1" },
            "GetTheme" => Palette("p"),
            _ => Rpc(StatusCode.Unavailable),
        });
        await c.ConnectAsync(CancellationToken.None);
        var a = await c.RequestInstallAsync("https://x/", CancellationToken.None);
        Assert.Equal(StatusCode.Unavailable, a.RpcError);
        Assert.Equal(HostState.NotRunning, c.State);
        await c.DisposeAsync();
    }

    [Fact]
    public async Task Not_connected_makes_no_call()
    {
        var (c, fake) = Make();
        var a = await c.RequestInstallAsync("https://x/", CancellationToken.None);
        Assert.Equal(new InstallAnswer(null, "", StatusCode.Unavailable), a);
        Assert.Empty(fake.Calls);
    }

    [Fact]
    public async Task Connect_again_after_not_running_retries()
    {
        var fail = true;
        var (c, fake) = Make();
        var inner = fake.Unary;
        fake.Unary = m => fail ? Rpc(StatusCode.Unavailable) : inner(m);
        await c.ConnectAsync(CancellationToken.None);
        Assert.Equal(HostState.NotRunning, c.State);
        fail = false;
        await c.ConnectAsync(CancellationToken.None);
        Assert.Equal(HostState.Connected, c.State);
        await c.DisposeAsync();
    }
}
