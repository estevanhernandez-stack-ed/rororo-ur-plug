# Run Brief: ur-plug-0-1

## Ask
"run the rest autonomously with take" (the owner, 2026-12-15 15:24 CST, after `/scope`)

## Source
- **Kind:** process step (the rest of the Cart chain after `/scope`)
- **Location:** `docs/scope.md`, then `docs/prd.md` and `docs/spec.md` written by this run

## Intent
Ur Plug 0.1.0 exists as a working, tested plugin on a branch, ready for the owner to review, tag and prove live.

## Done when
- `dotnet test tests/Ur-Plug.Tests/Ur-Plug.Tests.csproj -c Release -p:StandaloneTestsOnly=true` passes, and the full run with the sibling ROROROblox passes.
- `build/build-plugin.ps1` makes `plugin.zip`, `manifest.sha256`, `manifest.json` and `icon.png` locally.
- Every PRD requirement maps to a test or a named check in `report.md`.

## Out of scope
- Push, PR, merge, tag and release: the owner's word.
- The Ur Plug row in ROROROblox's `plugins-catalog.json`: the owner's word (held, written up).
- `icon.png` in the 5 sibling plugin releases: the owner's word (written up).
- Any live install through RoRoRo, and any launch of RoRoRo or Roblox.

## Inferred
- English only in 0.1.0; RoRoRo's consent sheet is already localized (from: scope "Who it's for", the decision is RoRoRo's sheet).
- Capability wording is a copied English table with a parity test against RoRoRo's resx, not a runtime read of RoRoRo's files (from: scope loose note "decided in /spec"; plugins reference only the contract).
- `autostartDefault` "off": a storefront opens when asked (from: Ur Score's manifest).
- No reconnect loop; Refresh retries the connection (from: spec, smallest move).
- Ur Score is the layout model over Ur Task: same size class, one window, no tray (from: sibling survey).
- Work on branch `feat/0.1.0` in the working tree (from: attended mode, push held).

## Mode
- **Mode:** Unattended
- **Triggered by:** the builder confirmed the recommendation (8 items): "unattended please" (15:33 CST). Auto mode is on.
- **Also asked:** "drop an issue in the other repos for the icons. We will probably end up building them from here." Filed before the run: rororo-ur-task#53, Ur-OCR#19, rororo-ur-afk#23, rororo-ur-mcp#14, Ur-Score#47.
