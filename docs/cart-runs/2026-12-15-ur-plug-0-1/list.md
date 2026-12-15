# Run List: ur-plug-0-1

- [ ] **1. Scaffold builds and its manifest tests pass**
  Spec ref: `docs/spec.md > Stack and layout, Manifest`
  What to build: Ur-Plug.csproj, Directory.Build.props, global.json, nuget.config, manifest.json, icon.png and icon.ico, LICENSE, NOTICE, .gitignore additions, src/App.xaml with an empty themed StoreWindow, tests/Ur-Plug.Tests with ManifestTests and VersionConsistencyTests. Size M.
  Acceptance: Done when `dotnet build Ur-Plug.csproj -c Release` has 0 errors and the standalone tests pass, with ManifestTests failing if a second capability is added.
  Verify: Run the standalone test command; add a capability locally and see ManifestTests fail; revert.
  Stop class: go

- [ ] **2. Network rules and catalog, manifest and icon readers**
  Spec ref: `docs/prd.md > R1, R2.1, R2.4, R3, R5.3; docs/spec.md > Network, Catalog, Manifest and icon`
  What to build: Net/UrPlugHttp, Net/BodyReader, Catalog/CatalogReader, ManifestReader, IconProbe, LetterTile, with stub-handler tests and the opt-in LiveCatalogTests. Size M.
  Acceptance: Done when CatalogReaderTests, ManifestReaderTests, IconProbeTests, LetterTileTests and UrPlugHttpTests pass, and no test reaches the network without URPLUG_LIVE_NETWORK=1.
  Verify: Standalone test command; grep the tests for real URLs outside LiveCatalogTests.
  Stop class: go

- [ ] **3. Capability and outcome words**
  Spec ref: `docs/prd.md > R2.2, R4.3, R4.6, R4.7; docs/spec.md > Words`
  What to build: Words/CapabilityWords (22 ids, English, copied from RoRoRo's Strings.resx), Words/OutcomeText, OutcomeTextTests, CapabilityWordsParityTests behind StandaloneTestsOnly. Size S.
  Acceptance: Done when OutcomeTextTests pass standalone and CapabilityWordsParityTests passes in the full run against the sibling ROROROblox.
  Verify: Run both test commands; change one word in the table and see the parity test fail; revert.
  Stop class: go

- [ ] **4. Host client: pipe, handshake, theme feed, RequestInstall**
  Spec ref: `docs/prd.md > R4, R5.5; docs/spec.md > Host client`
  What to build: Host/IHostClient, Host/HostClient, InstallAnswer, HostState; HostClientTests with a fake CallInvoker (header on every call, no deadline on RequestInstall, RpcException becomes an answer). Size M.
  Acceptance: Done when HostClientTests pass and nothing in the tests opens the real pipe.
  Verify: Standalone test command; grep the tests for "rororo-plugin-host" outside a constant check.
  Stop class: go

- [ ] **5. Theming follows the host**
  Spec ref: `docs/prd.md > R5.5; docs/spec.md > Theming`
  What to build: Theming/HostPalette and ThemeService from Ur Score, brushes in App.xaml, title-bar colour; palette merge tests. Depends on 4 for the feed. Size S.
  Acceptance: Done when the palette tests pass and every brush in XAML is a DynamicResource.
  Verify: Standalone test command; FenceTests' StaticResource-brush check (item 6) covers the XAML.
  Stop class: go

- [ ] **6. The storefront window**
  Spec ref: `docs/prd.md > R1 to R4; docs/spec.md > Window`
  What to build: UI/StoreWindow, StoreViewModel, CardViewModel, RelayCommand; cards with icon or letter tile, capabilities, Install and the outcome line; the status line states; FenceTests (R5.2, no MessageBox, no StaticResource brush, no ReadAsByteArrayAsync). Size L.
  Acceptance: Done when StoreViewModelTests (R1.5, R2.3, R2.4, R4.2, R4.4, R4.5) and FenceTests pass, and the app starts with no RoRoRo on a stub-free run showing the catalog and the R4.5 line.
  Verify: Standalone test command; start the built EXE once (RoRoRo is not started; the pipe is absent or the handshake refuses) and read the status line, then close it.
  Stop class: go

- [ ] **7. Build script, workflows and docs**
  Spec ref: `docs/prd.md > R6; docs/spec.md > Release`
  What to build: build/build-plugin.ps1, .github/workflows/test.yml and release.yml, README.md, CHANGELOG.md (0.1.0, unreleased), CLAUDE.md keystone. Size M.
  Acceptance: Done when build-plugin.ps1 makes the four artifacts locally with a matching hash, both workflow files parse as YAML, and the full test run passes.
  Verify: Run build-plugin.ps1; compare Get-FileHash of plugin.zip with manifest.sha256; parse the YAML.
  Stop class: go

- [ ] **8. The Ur Plug row in ROROROblox's catalog**
  Spec ref: `docs/scope.md > Loose implementation notes, The catalog row`
  What to build: one row in ROROROblox `docs/store/plugins-catalog.json` on a local ROROROblox branch, unpushed. It points at a release that does not exist until the owner tags 0.1.0, so it must not merge first. Size S.
  Acceptance: Done when the branch has the row, the ROROROblox full suite passes, and report.md names the order: tag Ur Plug, then merge the row, then run check-plugin-catalog-drift.ps1.
  Verify: ROROROblox full suite on the branch.
  Stop class: hold

## Not this run

- `icon.png` as a release asset in the 5 sibling plugin repos (scope, Icons): touches 5 other repos; the owner's word. Write-up in report.md.
- Tag and release 0.1.0, then the live RequestInstall proof and the 0.1.1 update proof (scope, What "done" looks like): the owner's word and a live RoRoRo.
