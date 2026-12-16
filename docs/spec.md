# RoRoRo Ur Plug 0.1.0: technical spec

Source: [prd.md](prd.md). Requirement ids (R1.1 and so on) refer to it. Written by Cart `/take` on 2026-12-15.

## Stack and layout

WPF on .NET 10 (`net10.0-windows`), the same shape as Ur Score (`Projects\Ur-Score`), which is the smaller sibling. One EXE project at the repo root, one xunit test project under `tests/`.

```
rororo-ur-plug/
  Ur-Plug.csproj            AssemblyName 626labs.ur-plug, RootNamespace Labs626.UrPlug, Version 0.1.0
  Directory.Build.props     copied from Ur Score (design-time obj split, obj glob exclusion)
  global.json, nuget.config copied from Ur Score (SDK 10.0.203 latestFeature, nuget.org only)
  manifest.json             R5.1
  icon.png, icon.ico        626 Labs mark; ApplicationIcon icon.ico
  LICENSE, NOTICE           as Ur Score (MIT, 626 Labs LLC)
  README.md, CHANGELOG.md, CLAUDE.md
  build/build-plugin.ps1    as Ur Task's, with icon.png also copied to artifacts/
  .github/workflows/test.yml, release.yml
  src/
    App.xaml(.cs)           single instance (Local\626labs.ur-plug.single-instance), opens StoreWindow
    Catalog/                pure: CatalogEntry, CatalogReader, PluginManifest, ManifestReader, IconProbe, LetterTile
    Net/                    UrPlugHttp (handler + client), BodyReader (size cap)
    Words/                  CapabilityWords (English table), OutcomeText (R4.3 table)
    Host/                   IHostClient, HostClient (pipe, header, handshake, theme, RequestInstall)
    Theming/                HostPalette, ThemeService (copied from Ur Score, namespace changed)
    UI/                     StoreWindow.xaml(.cs), StoreViewModel, CardViewModel, RelayCommand
  tests/Ur-Plug.Tests/
```

`ROROROblox.PluginContract` 0.15.0 and `Grpc.Net.Client` 2.70.0 are `PackageReference`s. The contract comes from NuGet on purpose, as in Ur Task: it is the path an outside plugin author takes.

## Manifest

```json
{
  "schemaVersion": 1,
  "id": "626labs.ur-plug",
  "name": "RoRoRo Ur Plug",
  "version": "0.1.0",
  "contractVersion": "1.0",
  "publisher": "626 Labs LLC",
  "description": "Browse RoRoRo's plugins, see what each one asks for, and install through RoRoRo's own consent sheet. Ur Plug never installs anything itself.",
  "capabilities": ["host.commands.request-install"],
  "icon": "icon.png",
  "autostartDefault": "off",
  "minHostVersion": "1.45.0.0",
  "entrypoint": "626labs.ur-plug.exe"
}
```

`VersionConsistencyTests` compares `manifest.json`'s version to the assembly's version, as Ur Task does. `ManifestTests` holds the capability list to exactly the one id (R5.1) and `minHostVersion` to `1.45.0.0`.

## Network (R5.3)

`UrPlugHttp.CreateHandler()` returns a `SocketsHttpHandler` with `UseCookies = false`, `AllowAutoRedirect = true`, `MaxAutomaticRedirections = 5`, and `ConnectTimeout` 10 s. One shared `HttpClient` with `Timeout` 20 s and User-Agent `RoRoRo-UrPlug/<assembly version>`.

After every response, `UrPlugHttp` checks `response.RequestMessage.RequestUri.Scheme == "https"`. A final address that is not https is a failure. GitHub's `latest/download` answers with a 302 to `objects.githubusercontent.com`, which is why redirects are on.

`BodyReader.ReadCappedAsync(HttpContent, int cap)` reads the stream into a buffer and stops at `cap + 1` bytes. Over the cap is a failure, not a truncation. Never `ReadAsByteArrayAsync` or `ReadAsStringAsync`. Caps: catalog 256 KB, manifest 64 KB, icon 512 KB.

All network code takes `HttpMessageHandler` or `HttpClient` from its caller, so tests pass a stub handler. No unit test makes a network call. One opt-in test, `LiveCatalogTests`, runs only with `URPLUG_LIVE_NETWORK=1`: it reads the real catalog and the five manifests and checks that every row parses. Without the variable it returns early and writes that it did not run.

## Catalog (R1)

```csharp
public sealed record CatalogEntry(string Id, string Name, string Description, string Publisher,
    string LatestVersion, Uri InstallUrl, string? MinHostVersion);

public sealed record CatalogRead(IReadOnlyList<CatalogEntry> Entries, int Skipped);

public static class CatalogReader
{
    public const string Url = "https://github.com/estevanhernandez-stack-ed/ROROROblox/releases/latest/download/plugins-catalog.json";
    public static CatalogRead Parse(ReadOnlySpan<byte> json);          // throws CatalogException when the root is not a list or the JSON is bad
    public static Task<CatalogRead> FetchAsync(HttpClient http, CancellationToken ct);
}
```

`Parse` walks the list with `JsonDocument`, one row at a time, the host's `StoreShape` rule: a row that is not an object, or has a missing or non-string `id`, `name` or `installUrl`, or an `installUrl` that is not an absolute `https` URI, is skipped and counted (R1.3). `description`, `publisher` and `latestVersion` default to empty. An `installUrl` with no trailing slash gets one, so `<installUrl>manifest.json` resolves inside the folder. The passed-on URL for RequestInstall is the row's string, unchanged (R4.1).

## Manifest and icon (R2, R3)

```csharp
public sealed record PluginManifest(string Id, IReadOnlyList<string> Capabilities);
public static class ManifestReader
{
    public static PluginManifest Parse(ReadOnlySpan<byte> json);       // throws on bad JSON or missing id
    public static Task<PluginManifest> FetchAsync(HttpClient http, Uri installUrl, CancellationToken ct);
}
public static class IconProbe
{
    public static Task<byte[]?> FetchAsync(HttpClient http, Uri installUrl, CancellationToken ct); // null on any failure
    public static bool IsPng(ReadOnlySpan<byte> bytes);                // the 8-byte PNG signature
}
public static class LetterTile
{
    public static string LetterFor(string name);                       // strips "RoRoRo " then "Ur ", first letter or digit, upper; "?" when none
}
```

`IconProbe` reads `<installUrl>icon.png` first. When that fails and the install URL is `https://github.com/<owner>/<repo>/releases/...` (host exactly `github.com`, case-insensitive; owner and repo are the first two path segments, the third is `releases`), it reads `https://raw.githubusercontent.com/<owner>/<repo>/HEAD/icon.png` through the same capped https GET (512 KB, PNG signature). Owner and repo may hold only letters, digits, `-`, `_` and `.`; the Uri is built from those segments, never from escaped text, and any other segment or URL shape gets no fallback.

Manifest `capabilities` entries that are not strings are skipped. Manifests and icons load in parallel, at most 4 at a time, after the catalog. A card whose manifest id differs from its row id gets R2.4.

## Words (R2.2, R4.3)

`CapabilityWords.Display(string id)` returns the English text of RoRoRo's `Plugin_Cap_*` strings for the 22 ids in RoRoRo's `PluginCapability`, and `Unknown capability: {id}` for any other id. The table is copied from `ROROROblox/src/ROROROblox.App/Properties/Strings.resx` on 2026-12-15.

`CapabilityWordsParityTests` reads that resx from the sibling checkout (`..\ROROROblox\`) and fails on any difference in ids or text. It lives behind `StandaloneTestsOnly`: the standalone run compiles it out, and the `host-integration` job in `test.yml` checks out ROROROblox beside this repo and runs it. A missing sibling in a full run is a failure, not a skip.

`OutcomeText.For(string outcome, string detail)` returns the R4.3 table. `OutcomeText.ForRpc(StatusCode code)` returns R4.6 for `PermissionDenied` and `FailedPrecondition`, and R4.7 for `Unavailable`, `Cancelled`, `Internal` and `Unknown`.

## Host client (R4)

```csharp
public interface IHostClient : IAsyncDisposable
{
    HostState State { get; }                  // NotRunning, Refused, Connected
    string? HostVersion { get; }
    event Action<ThemePalette>? ThemeChanged;
    Task ConnectAsync(CancellationToken ct);  // never throws for "not running"; sets State
    Task<InstallAnswer> RequestInstallAsync(string installUrl, CancellationToken ct);
}
public sealed record InstallAnswer(string? Outcome, string Detail, StatusCode? RpcError);
```

`HostClient` follows Ur Score's `HostClient` and Ur Task's `PluginClient`:

- A named pipe `rororo-plugin-host` through `SocketsHttpHandler.ConnectCallback`, connect timeout 3 s.
- `x-plugin-id: 626labs.ur-plug` on every call (Ur Score's `Metadata` approach).
- `Handshake` with `ContractVersion "1.0"`. A refused handshake sets `Refused` and keeps the reason for the status line.
- `GetTheme` once, then `SubscribeThemeChanged` on a background task. Both are ungated in the host (`RpcMethodCapabilityMap`). A failure keeps the Brand palette and does not change `State`.
- `RequestInstallAsync` has **no deadline**: the host waits for a person at its consent sheet. Cancellation comes only from the window closing. An `RpcException` returns an `InstallAnswer` with `RpcError` set; it is never thrown to the UI.

`ConnectAsync` runs once when the window opens. No reconnect loop in 0.1.0: the status line says how to get a connection (R4.5), and the Refresh button also retries the connection when `State` is not `Connected`.

## Theming (R5.5)

Copy Ur Score's `HostPalette` and `ThemeService` (namespace `Labs626.UrPlug.Theming`). Brushes are replaced in `Application.Resources`, never mutated, and XAML uses `DynamicResource` only. The fallback is RoRoRo's Brand palette.

## Window (R1 to R4)

`StoreWindow`: title "RoRoRo Ur Plug", 900 by 640, min 560 by 420, themed title bar (as Ur Score).

- **Top bar:** "Plugins for RoRoRo" in Space Grotesk-style display weight; the status line under it; a Refresh button on the right.
- **Status line:** one of "Reading RoRoRo's catalog.", "5 plugins. Install asks RoRoRo first.", "Couldn't read RoRoRo's catalog: <reason>." (with Try again), "Open Ur Plug from RoRoRo to install plugins." (R4.5), plus " 1 row left out." when `Skipped > 0`.
- **Cards:** a vertical `ItemsControl` in a `ScrollViewer`, one card a row: 64 px icon or letter tile; name (bold), "publisher · v<version>"; description (wrapping); "Asks RoRoRo for:" with one bullet line a capability; the Install button and the outcome line under it.
- Install button: `AutomationProperties.Name` "Install <name>". Enabled when `State == Connected`, no request is open, and the card has no id mismatch.
- No modal dialogs in 0.1.0. Every message is inline.

`StoreViewModel` holds the cards and the state, and takes `IHostClient`, `HttpClient` and a `Func<Action, Task>` dispatcher, so tests drive it with no window and no network.

## Tests

| Test file | What it proves |
|---|---|
| `ManifestTests` | R5.1: one capability, minHostVersion, id, entrypoint matches AssemblyName |
| `VersionConsistencyTests` | manifest version equals the assembly version |
| `CatalogReaderTests` | R1.3 skips and counts; order kept; trailing slash; not-a-list throws; over-cap refused |
| `ManifestReaderTests`, `IconProbeTests`, `LetterTileTests` | R2, R3 parsing and fallbacks |
| `UrPlugHttpTests` | R5.3: UseCookies false, 5 redirects, UA string, http final address refused, cap |
| `OutcomeTextTests` | R4.3, R4.6, R4.7 strings |
| `StoreViewModelTests` | R1.5, R2.3, R2.4, R4.2, R4.4, R4.5 with a fake host and a stub handler |
| `HostClientTests` | header added on every call; no deadline on RequestInstall; RpcException becomes an answer |
| `FenceTests` | R5.2 (no `plugin.zip`, `Process.Start`, plugins folder), no `MessageBox`, no `StaticResource` brush, no `ReadAsByteArrayAsync` |
| `CapabilityWordsParityTests` | host-integration only: the table equals RoRoRo's resx |
| `LiveCatalogTests` | opt-in, `URPLUG_LIVE_NETWORK=1` |

Commands:

```
dotnet build Ur-Plug.csproj -c Release
dotnet test tests/Ur-Plug.Tests/Ur-Plug.Tests.csproj -c Release -p:StandaloneTestsOnly=true   # the commit gate
dotnet test tests/Ur-Plug.Tests/Ur-Plug.Tests.csproj -c Release                                # with the sibling ROROROblox
```

## Release

`build/build-plugin.ps1` publishes win-x64 self-contained into `artifacts/publish`, zips it to `artifacts/plugin.zip`, writes `manifest.sha256` (lowercase hex, one line, no newline), and copies `manifest.json` and `icon.png` to `artifacts/`.

`release.yml` on a `v*` tag: the tag-against-manifest check and the dated CHANGELOG check (Ur Task's step, verbatim apart from names), both test runs, `build-plugin.ps1`, then `softprops/action-gh-release` with the four files. `test.yml`: `unit-tests` (standalone) and `host-integration` (sibling checkout), on push to main, pull requests, dispatch and a daily schedule.
