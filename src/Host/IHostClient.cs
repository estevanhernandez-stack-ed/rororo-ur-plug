using Grpc.Core;
using ROROROblox.PluginContract;

namespace Labs626.UrPlug.Host;

public enum HostState { NotRunning, Refused, Connected }

/// <summary>What RoRoRo answered. <see cref="RpcError"/> is set when no answer came back.</summary>
public sealed record InstallAnswer(string? Outcome, string Detail, StatusCode? RpcError);

public interface IHostClient : IAsyncDisposable
{
    HostState State { get; }
    string? HostVersion { get; }
    string? RefuseReason { get; }
    event Action<ThemePalette>? ThemeChanged;

    /// <summary>Never throws for "not running"; sets <see cref="State"/>.</summary>
    Task ConnectAsync(CancellationToken ct);

    Task<InstallAnswer> RequestInstallAsync(string installUrl, CancellationToken ct);
}
