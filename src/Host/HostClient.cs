using System.IO.Pipes;
using System.Net.Http;
using Grpc.Core;
using Grpc.Net.Client;
using ROROROblox.PluginContract;

namespace Labs626.UrPlug.Host;

/// <summary>The pipe, the handshake, the theme feed and the one install call (PRD R4).</summary>
public sealed class HostClient : IHostClient
{
    public const string PipeName = "rororo-plugin-host";
    public const string ContractVersion = "1.0";

    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);

    private readonly Metadata _headers;
    private readonly Func<CallInvoker>? _invokerFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly object _gate = new();
    private GrpcChannel? _channel;
    private RoRoRoHost.RoRoRoHostClient? _client;
    private Task? _themeTask;
    private bool _disposed;

    public HostClient(string pluginId = "626labs.ur-plug", Func<CallInvoker>? invokerFactory = null)
    {
        _headers = new Metadata { { "x-plugin-id", pluginId } };
        _invokerFactory = invokerFactory;
        PluginId = pluginId;
    }

    public string PluginId { get; }
    public HostState State { get; private set; } = HostState.NotRunning;
    public string? HostVersion { get; private set; }
    public string? RefuseReason { get; private set; }
    public event Action<ThemePalette>? ThemeChanged;

    public async Task ConnectAsync(CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (State == HostState.Connected) return;

        RoRoRoHost.RoRoRoHostClient client;
        try
        {
            client = Build();
            var reply = await client.HandshakeAsync(
                new HandshakeRequest { PluginId = PluginId, ContractVersion = ContractVersion },
                Options(ct, withDeadline: true)).ConfigureAwait(false);

            if (!reply.Accepted)
            {
                HostVersion = null;
                RefuseReason = string.IsNullOrWhiteSpace(reply.RejectReason)
                    ? "RoRoRo refused the connection without saying why."
                    : reply.RejectReason;
                State = HostState.Refused;
                Teardown();
                return;
            }

            HostVersion = reply.HostVersion;
            RefuseReason = null;
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            HostVersion = null;
            State = HostState.NotRunning;
            Teardown();
            return;
        }

        State = HostState.Connected;

        try
        {
            var palette = await client.GetThemeAsync(new Empty(), Options(ct, withDeadline: true)).ConfigureAwait(false);
            ThemeChanged?.Invoke(palette);
        }
        catch (RpcException)
        {
            // Ungated and cosmetic: keep the Brand palette and stay connected.
        }

        _themeTask = Task.Run(() => FollowThemeAsync(client, _lifetime.Token));
    }

    public async Task<InstallAnswer> RequestInstallAsync(string installUrl, CancellationToken ct)
    {
        var client = _client;
        if (State != HostState.Connected || client is null)
            return new InstallAnswer(null, "", StatusCode.Unavailable);

        try
        {
            // No deadline: the host waits for a person at its consent sheet.
            var result = await client.RequestInstallAsync(
                new InstallRequest { Url = installUrl },
                Options(ct, withDeadline: false)).ConfigureAwait(false);
            return new InstallAnswer(result.Outcome, result.Detail, null);
        }
        catch (RpcException ex)
        {
            if (ex.StatusCode == StatusCode.Unavailable)
            {
                State = HostState.NotRunning;
                HostVersion = null;
                Teardown();
            }
            return new InstallAnswer(null, "", ex.StatusCode);
        }
    }

    private async Task FollowThemeAsync(RoRoRoHost.RoRoRoHostClient client, CancellationToken ct)
    {
        try
        {
            using var call = client.SubscribeThemeChanged(new SubscriptionRequest(), Options(ct, withDeadline: false));
            await foreach (var palette in call.ResponseStream.ReadAllAsync(ct).ConfigureAwait(false))
                ThemeChanged?.Invoke(palette);
        }
        catch (Exception)
        {
            // The stream ending is not worth a message; the palette in use stays.
        }
    }

    private CallOptions Options(CancellationToken ct, bool withDeadline) =>
        new(headers: _headers,
            deadline: withDeadline ? DateTime.UtcNow.Add(CallTimeout) : null,
            cancellationToken: ct);

    private RoRoRoHost.RoRoRoHostClient Build()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            CallInvoker invoker;
            if (_invokerFactory is not null)
            {
                invoker = _invokerFactory();
            }
            else
            {
                _channel = GrpcChannel.ForAddress("http://pipe", new GrpcChannelOptions
                {
                    HttpHandler = new SocketsHttpHandler
                    {
                        ConnectTimeout = ConnectTimeout,
                        ConnectCallback = async (_, token) =>
                        {
                            var pipe = new NamedPipeClientStream(
                                ".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                            await pipe.ConnectAsync(token).ConfigureAwait(false);
                            return pipe;
                        },
                    },
                });
                invoker = _channel.CreateCallInvoker();
            }
            return _client = new RoRoRoHost.RoRoRoHostClient(invoker);
        }
    }

    private void Teardown()
    {
        lock (_gate)
        {
            _channel?.Dispose();
            _channel = null;
            _client = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _lifetime.Cancel();
        var task = _themeTask;
        if (task is not null)
        {
            try { await task.ConfigureAwait(false); } catch (Exception) { }
        }
        Teardown();
        _lifetime.Dispose();
    }
}
