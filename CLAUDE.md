# RoRoRo Ur Plug

> **Persona:** inherits **The Architect** from `~/.claude/CLAUDE.md`. Nothing to re-establish.

A first-party RoRoRo plugin: a storefront that lists RoRoRo's catalog and asks the host to install a plugin through RoRoRo's own consent sheet. WPF, .NET 10, distributed as a plugin release, not through the Store. Spec in `docs/spec.md`, scope in `docs/scope.md`.

## Gotchas

- **Build the csproj, never a .sln.** `dotnet build Ur-Plug.csproj -c Release`.
- **Two test commands.** The gate: `dotnet test tests/Ur-Plug.Tests/Ur-Plug.Tests.csproj -c Release -p:StandaloneTestsOnly=true`. The full run drops the flag and needs the host repo beside this one (`<parent>/rororo-ur-plug`, `<parent>/ROROROblox`).
- **The parity test fails, never skips, without the host.** `CapabilityWordsParityTests` holds `CapabilityWords` to RoRoRo's resx. It finds `../ROROROblox`, or `ROROROBLOX_DIR`. CI's `host-integration` job exists so this never rots; do not drop it for speed.
- **The contract comes from NuGet on purpose.** `ROROROblox.PluginContract` is a `PackageReference`, the path an outside plugin author takes. Do not turn it into a project reference.
- **The four principles are rules, and two are fenced.** `FenceTests` fails on any install path of Ur Plug's own (`plugin.zip`, `Process.Start`, a plugins folder) and `ManifestTests` holds the one capability. Catalog-only listing and no ratings, counts or featured slot have no test: they hold by review. A change that touches any of the four is a scope decision for the owner, not a test fix. **One exemption, the owner's ruling 2026-12-16:** `src/UI/LinkOpener.cs` may hold `Process.Start` for the card's Source link, and `SystemLinkOpener` opens only an address that `GitHubRepoLink.IsRepoPage` accepts (`https://github.com/<owner>/<repo>`). A second exemption, or a looser guard, is a new decision.
- **`RequestInstall` has no deadline, on purpose.** The host waits for a person at its consent sheet. A deadline would turn a slow click into a failure.
- **Network rules.** Every client uses `UseCookies=false`, follows at most 5 redirects, and accepts only an `https` final address. Body caps: catalog 256 KB, manifest 64 KB, icon 512 KB. Read every body through `BodyReader`, never `ReadAsByteArrayAsync`. User-Agent is `RoRoRo-UrPlug/<version>`.
- **`manifest.json` lists exactly one capability.** `ManifestTests` holds the list to `host.commands.request-install`.
- **Version lives in two places.** The csproj `<Version>` and `manifest.json`. `VersionConsistencyTests` fails if they differ.
- **Theme comes from the host.** No stock `MessageBox`; XAML brushes are `DynamicResource` only (`ThemeFenceTests`).

## Release

1. Date the CHANGELOG entry (`## 0.1.0 (unreleased)` becomes `## 0.1.0 (YYYY-MM-DD)`). The release workflow refuses "unreleased" on a full tag.
2. Tag `vX.Y.Z` on main. `release.yml` checks the tag against `manifest.json`, runs both test suites, runs `build/build-plugin.ps1`, and attaches `manifest.json`, `manifest.sha256`, `plugin.zip` and `icon.png`.
3. Add Ur Plug's row to RoRoRo's `docs/store/plugins-catalog.json`. That is a separate ROROROblox change and merges only after the release exists. Run `check-plugin-catalog-drift.ps1` before RoRoRo's next stamp.

## Icon

- `icon.png` and `icon.ico` come from `build/make-icon.py` (the plugin family shape: navy tile, isometric slab, one white glyph). Edit the script and rerun it; never edit the PNG by hand. Every colour is a constant at the top, so a themed variant is a palette swap.
