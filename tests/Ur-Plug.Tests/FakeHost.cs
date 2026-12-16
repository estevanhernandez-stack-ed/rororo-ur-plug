using Grpc.Core;
using Labs626.UrPlug.Host;
using ROROROblox.PluginContract;

namespace Labs626.UrPlug.Tests;

/// <summary>A host with no pipe. State is settable; installs answer from a script or stay open on a gate.</summary>
internal sealed class FakeHost : IHostClient
{
    public HostState State { get; set; } = HostState.Connected;
    public HostState StateAfterConnect { get; set; } = HostState.Connected;
    public string? HostVersion { get; set; } = "1.45.0.0";
    public string? VersionAfterConnect { get; set; }
    public string? RefuseReason => null;
    public int ConnectCalls { get; private set; }
    public List<string> Requests { get; } = new();

    /// <summary>The answer the next install returns. Ignored when <see cref="Gate"/> is set.</summary>
    public InstallAnswer Answer { get; set; } = new("installed", "", null);

    /// <summary>When set, an install waits on this until the test completes it.</summary>
    public TaskCompletionSource<InstallAnswer>? Gate { get; set; }

    /// <summary>Set by the test to see that an install request has started.</summary>
    public TaskCompletionSource? Started { get; set; }

    /// <summary>Runs when an install call is about to return, to change the host's state the way the real client does.</summary>
    public Action? AfterInstall { get; set; }

    public event Action<ThemePalette>? ThemeChanged { add { } remove { } }

    public Task ConnectAsync(CancellationToken ct)
    {
        ConnectCalls++;
        State = StateAfterConnect;
        if (VersionAfterConnect is not null) HostVersion = VersionAfterConnect;
        return Task.CompletedTask;
    }

    public async Task<InstallAnswer> RequestInstallAsync(string installUrl, CancellationToken ct)
    {
        Requests.Add(installUrl);
        Started?.TrySetResult();
        var answer = Gate is not null ? await Gate.Task : Answer;
        AfterInstall?.Invoke();
        return answer;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public static InstallAnswer Rpc(StatusCode code) => new(null, "", code);
}
