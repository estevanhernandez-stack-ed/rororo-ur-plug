<!-- The ledger. Every inference, default, substitution and mid-run class
     upgrade lands here, numbered D1, D2, and so on. Append only. -->

# Decisions: ur-plug-0-1

## D1
- **Decision:** Ur Score is the layout model, not Ur Task.
- **Why:** Same size class: one window, no tray, two to three host calls. Ur Task's tray, hotkeys and input hooks have no place in a storefront.
- **Alternative not taken:** Ur Task's layout (PluginRuntime, tray service, app.manifest).
- **Item:** 1 to 6
- **How to reverse:** Restructure on a later branch; nothing outside the repo depends on the layout.

## D2
- **Decision:** Capability wording is an English table copied from RoRoRo's `Strings.resx`, with a parity test that runs only with the sibling ROROROblox checkout.
- **Why:** Plugins reference only the contract package, never the app, so a runtime read of RoRoRo's strings is not available. The parity test catches drift in CI's host-integration job.
- **Alternative not taken:** Show raw capability ids; or add a host RPC that returns the words (needs RoRoRo 1.46).
- **Item:** 3
- **How to reverse:** Replace the table with an RPC when the host offers one.

## D3
- **Decision:** English only in 0.1.0.
- **Why:** RoRoRo's consent sheet, which is where the user decides, is already in nine languages. Ur Plug's own text is short.
- **Alternative not taken:** Mirror RoRoRo's nine resx sets.
- **Item:** 3, 6
- **How to reverse:** Add resx files in a later version.

## D4
- **Decision:** No live start of the built Ur Plug in item 6. The check is tests only.
- **Why:** The confirmation asked for the owner's OK on one start that reads the live catalog. The answer chose unattended mode and did not address the start, so the conservative reading holds: no unasked network reads and no window on the owner's desktop while unattended.
- **Alternative not taken:** Start it once with a pipe-name override.
- **Item:** 6
- **How to reverse:** The owner starts `artifacts/publish/626labs.ur-plug.exe` during review.

## D5
- **Decision:** Item 8 (the catalog row) is built in a ROROROblox worktree on a local branch `cart/ur-plug-catalog-row`, cut from `origin/main`, created with `git worktree add` because the run helper manages only this repo.
- **Why:** The row lives in another repo. The owner's ROROROblox checkout (on `ci/velopack-artifact-signing`) must not be touched.
- **Alternative not taken:** Skip the item and write it up only.
- **Item:** 8
- **How to reverse:** `git -C ROROROblox worktree remove <path>` and delete the branch.

## D6
- **Decision:** The icon issues were filed in all five sibling repos before the run, on the owner's word ("drop an issue in the other repos for the icons"). Ur-OCR and Ur AFK have no `release.yml`, so their issues say to attach the file by hand or add it when a workflow lands.
- **Why:** The owner asked for it in the run's start message. Filing is remote, so it happened before the unattended part began.
- **Alternative not taken:** Hold the issues for the push step.
- **Item:** none (Not this run)
- **How to reverse:** Close the issues.

## D7
- **Decision:** The icon files are Ur Score's `icon.png` and `icon.ico`, copied as they are, for 0.1.0.
- **Why:** No Ur Plug mark exists yet. The owner said the plugin icons will probably be built from here.
- **Alternative not taken:** Draw a new mark inside the run (design work, needs the owner's eye).
- **Item:** 1
- **How to reverse:** Replace both files before the tag. Ur Plug's own icon is a release asset, so the art must be right before 0.1.0 ships.

## D8
- **Decision:** `LetterTile` strips "RoRoRo" and "Ur" only as whole words ("Urban" stays "U"), and reads `ROROROBLOX_DIR` before the sibling folder for the parity test.
- **Why:** The spec's "strip `Ur `" rule could not give "?" for a bare "Ur". The run's worktrees sit under `~/.cwt`, where no sibling ROROROblox exists, so the parity test needs a path override. With neither path, it fails, never skips.
- **Alternative not taken:** Prefix stripping; a skip when the sibling is missing.
- **Item:** 2, 3
- **How to reverse:** Edit `LetterTile` and `CapabilityWordsParityTests`.

## D9
- **Decision:** The host client puts `x-plugin-id` on each call through `CallOptions` headers, gives handshake and `GetTheme` a 5 s deadline and `RequestInstall` none, and tears the channel down after a refused handshake or an `Unavailable` answer, so Refresh reconnects clean.
- **Why:** The host waits on a person at its consent sheet. A dead pipe must not keep a stale channel.
- **Alternative not taken:** A wrapping CallInvoker (Ur Task's way); a reconnect loop.
- **Item:** 4
- **How to reverse:** `src/Host/HostClient.cs`.

## D10
- **Decision:** `ThemeService.Start()` is the only place that defines the brushes. The placeholders in `App.xaml` are gone.
- **Why:** One source of truth. `DynamicResource` tolerates the moment before `Start()` runs.
- **Alternative not taken:** Keep `App.xaml` values equal to Brand.
- **Item:** 5
- **How to reverse:** Re-add the brushes to `App.xaml`.

## D11
- **Decision:** When the helper's worktree removal for item 5 failed (Windows "Permission denied", most likely a test process still holding a file), the empty folder was removed with `rmdir`. `start --item 5` then re-created the worktree, and `finish` completed the item.
- **Why:** The merge into `cart/ur-plug-0-1` had already happened (c1e5a73); only the cleanup step failed. `state.json` was not edited by hand.
- **Alternative not taken:** Edit `state.json`, or shut down dotnet build servers that other sessions may be using.
- **Item:** 5
- **How to reverse:** Nothing to reverse.

## D12
- **Decision:** CLAUDE.md was corrected after item 7's worker wrote that `FenceTests` holds all four principles. Two are tested: no install path of Ur Plug's own (`FenceTests`) and the one capability (`ManifestTests`). Catalog-only listing and no ratings, counts or featured slot hold by review only.
- **Why:** A keystone that overstates its guards is worse than none. Commit 99026bc.
- **Alternative not taken:** Write fences for the other two in this run. A "no ratings" fence has no clear string to ban.
- **Item:** 7
- **How to reverse:** Add tests and restore the stronger wording.

## D13
- **Decision:** Accepted item 6's choices as built: a card whose manifest lists no capabilities says "It asks RoRoRo for nothing."; a card with a mismatched manifest id shows no capabilities; `CyanColor` and `MagentaColor` are published as `Color` resources for the letter tile's gradient; the scrollbar keeps the default Windows look; `App.OnExit` waits up to 2 s for the host client to close.
- **Why:** Each one is small and fits the PRD. The 2 s wait on the UI thread is bounded, and the theme subscription is disposed first, so it cannot wait on the dispatcher.
- **Alternative not taken:** An empty capability list with no text; a themed scrollbar (cosmetic, later).
- **Item:** 6
- **How to reverse:** `src/UI/StoreViewModel.cs`, `src/UI/StoreWindow.xaml`, `src/App.xaml.cs`.

## D14
- **Decision:** The close-out gates (vibe-test, vibe-sec) were not run. Both are reported as not evaluated.
- **Why:** The vibe-sec gate reads a prior `/vibe-sec:audit`, and none exists for this repo. The vibe-test gate has exited 2 on win32 before. The repo's own checks ran instead: Release build with 0 warnings, 177 standalone and 178 full tests on the integration branch.
- **Alternative not taken:** Run `/vibe-sec:audit` inside the run.
- **Item:** close-out
- **How to reverse:** Run `/vibe-sec:audit` and `/vibe-test:gate` in the integration worktree during review.
