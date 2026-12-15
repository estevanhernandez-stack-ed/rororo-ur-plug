# Run report: ur-plug-0-1

**7 merged, 1 held, 0 parked, 0 stopped.** Ur Plug 0.1.0 is built and tested on the local branch `cart/ur-plug-0-1`. Nothing was pushed. Run time: 15:33 to 16:08 CST, 2026-12-15.

## 1. Ready to push

The integration branch is `cart/ur-plug-0-1` at 09914f6 (worktree `C:\Users\estev\.cwt\rororo-ur-plug-ur-plug-0-1\int`). It holds 15 commits on top of `origin/main` (75120a1): the PRD and spec, 7 items and their merges, and one docs fix.

Checks run on the integration branch at close:

- `dotnet build Ur-Plug.csproj -c Release`: 0 warnings, 0 errors.
- Standalone tests (`-p:StandaloneTestsOnly=true`): 177 of 177 pass.
- Full tests with `ROROROBLOX_DIR=C:\Users\estev\Projects\ROROROblox`: 178 of 178 pass. The extra test is the capability-wording parity test.
- `build/build-plugin.ps1` (item 7, same code): it made `plugin.zip` (62.7 MB), `manifest.sha256`, `manifest.json` and `icon.png`. The hash matches. The EXE, the manifest and the icon sit at the zip root.
- Both workflow files parse as YAML. Neither has run on GitHub yet.

To push, from `C:\Users\estev\Projects\rororo-ur-plug`:

```
git push -u origin cart/ur-plug-0-1
gh pr create --base main --head cart/ur-plug-0-1 --title "Ur Plug 0.1.0" --body-file <body>
```

The PR's first CI run is the first real run of `test.yml`, including the `host-integration` job.

## 2. Waiting on you

**Item 8: the Ur Plug row in RoRoRo's catalog.**
- Branch: `cart/ur-plug-catalog-row` in ROROROblox at f52d6957, cut from `origin/main` 7931af8c.
- Worktree: `C:\Users\estev\.cwt\rrr-catrow`.
- Check: the ROROROblox full suite passed on it: 5129 unit tests and 29 harness tests (1 harness test skipped by design, 19 opt-in unit tests skipped).
- Why it is held: the row points at `rororo-ur-plug/releases/latest/download/`, which is empty until 0.1.0 is released. Merged first, it would list a plugin that cannot install.
- Order:
  1. Merge Ur Plug.
  2. Tag v0.1.0 and let the release workflow finish.
  3. Push this branch, run `scripts/check-plugin-catalog-drift.ps1`, and merge.
  4. The row reaches users with RoRoRo's next release.

## 3. Parked

None.

## 4. Stopped and not this run

- **`icon.png` in the 5 sibling releases.** Issues are filed: rororo-ur-task#53, Ur-OCR#19, rororo-ur-afk#23, rororo-ur-mcp#14 and Ur-Score#47. Each repo already has an `icon.png`. Ur Task, Ur MCP and Ur Score add one line to their `release.yml`. Ur OCR and Ur AFK have no release workflow, so the file is attached by hand. Until then, Ur Plug shows lettered tiles for them.
- **Tag, release and the live proof.** After the tag:
  1. Install Ur Plug in a released RoRoRo 1.45.
  2. Install one plugin from Ur Plug. This is the first live `RequestInstall`.
  3. Ship 0.1.1 with a small visible change.
  4. Watch RoRoRo's Plugins window offer the update. This is the first real plugin update.
  5. Record both in RoRoRo's ledger.

## Before the tag

- **Ur Plug's icon is Ur Score's placeholder (D7).** `icon.png` and `icon.ico` are a straight copy. Ur Plug's own icon is a release asset, so the art must be right before 0.1.0.
- **Date the CHANGELOG.** It reads `## 0.1.0 (unreleased)`, and `release.yml` refuses a full tag until it is dated.
- **Nobody has seen the window.** Item 6 was checked with tests only (D4). Two tests load the XAML on an STA thread and lay out two cards. Start `artifacts\publish\626labs.ur-plug.exe` from the item 7 worktree build once and compare it to what you expect. With no RoRoRo connected, the status line should read "N plugins. Open Ur Plug from RoRoRo to install plugins."

## Requirements to checks

| Req | Held by |
|---|---|
| R1.1 to R1.5 | `CatalogReaderTests`, `StoreViewModelTests` (failure line and Try again, skipped count, order, refresh) |
| R2.1 to R2.4 | `ManifestReaderTests`, `StoreViewModelTests` (loading text, manifest failure keeps Install, id mismatch), `CapabilityWordsTests`, `CapabilityWordsParityTests` |
| R3.1, R3.2 | `IconProbeTests`, `LetterTileTests`, `StoreViewModelTests` (tile when no icon) |
| R4.1 to R4.7 | `StoreViewModelTests` (exact URL, one request at a time, outcomes, nothing before a click, not connected, RPC errors), `OutcomeTextTests`, `HostClientTests` (no deadline, errors become answers) |
| R5.1 | `ManifestTests`, `VersionConsistencyTests` |
| R5.2 | `FenceTests` |
| R5.3 | `UrPlugHttpTests` |
| R5.4 | By review: no account RPC in `HostClient`, no file writes in `src/` |
| R5.5 | `ThemeServiceTests`, `HostPaletteTests`, `ThemeFenceTests`, `FenceTests` (no MessageBox) |
| R6.1, R6.2 | `release.yml` steps (not run until a tag) |

## Decisions to skim

All 14 are in `decisions.md`. The ones that matter most:

- **D4:** no live start of Ur Plug during the run.
- **D7:** placeholder icon.
- **D12:** CLAUDE.md corrected. Two of the four principles are tested; two hold by review.
- **D13:** item 6's small UI calls, including "It asks RoRoRo for nothing." and a bounded 2 s wait at exit.

## Notes

- **Close-out gates (D14):** vibe-test and vibe-sec were not evaluated. Run `/vibe-sec:audit` and the gates during review if you want them.
- **Uncommitted run files:** `docs/cart-runs/2026-12-15-ur-plug-0-1/` sits uncommitted on `feat/0.1.0` in your checkout. Your tree was clean at the start of the run.
- **Worktree hiccup:** item 5's worktree removal failed once on a Windows file lock. The helper re-created the worktree and finished the item (D11).
- **Cleanup:** after review, run `node <cart>/scripts/cart-run.js cleanup --run docs/cart-runs/2026-12-15-ur-plug-0-1`, and remove the ROROROblox worktree once item 8 merges.
