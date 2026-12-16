# RoRoRo Ur Plug 0.1.0: product requirements

Source: [scope.md](scope.md), with the owner's rulings of 2026-12-15. Written by Cart `/take` on 2026-12-15.

## Problem

A clan member on the Store build of RoRoRo has no plugin library in the app. Microsoft Store policy 10.2.2 keeps the catalog out of the packaged app. To install a plugin today they find a web page, copy a link and paste it into RoRoRo. Ur Plug puts the catalog in a window, and RoRoRo keeps every install decision.

## Users

1. **The clan member** who runs RoRoRo from the Store and has never installed a plugin.
2. **The release.** Ur Plug is the first live caller of `RequestInstall` (RoRoRo 1.45) and, with 0.1.1, the first real plugin update through RoRoRo's update path.

## Requirements

Each requirement has acceptance criteria that a test or a named check can prove.

### R1. One card for each catalog plugin

- **R1.1** Ur Plug reads `plugins-catalog.json` from `https://github.com/estevanhernandez-stack-ed/ROROROblox/releases/latest/download/plugins-catalog.json`. It reads it once when the window opens. A Refresh button reads it again.
- **R1.2** Each card shows the plugin's name, publisher, latest version and description, as the catalog gives them. Ur Plug adds no rating, no count and no "featured" mark.
- **R1.3** A row with no id, no name or an install link that is not `https` is left out. The other rows still show. The window says how many rows it left out.
- **R1.4** Cards keep the catalog's order.
- **R1.5** A catalog that cannot be read (no network, an HTTP error, a body over the size cap, JSON that is not a list) shows one line that says so, and a Try again button. It never shows an empty store with no reason.

### R2. What each plugin asks for

- **R2.1** For each card, Ur Plug reads `<installUrl>manifest.json` once per session.
- **R2.2** The card lists each capability in RoRoRo's consent-sheet English wording. An id Ur Plug does not know shows as "Unknown capability: <id>", the host's own wording.
- **R2.3** While the manifest loads, the card says "Reading what it asks for." If the manifest cannot be read, the card says so. The Install button stays available, because RoRoRo's consent sheet shows the capabilities before anything installs.
- **R2.4** If the manifest's `id` is not the catalog row's `id`, the card says "The plugin's manifest names a different id." and disables Install. RoRoRo would refuse it too.

### R3. Icons

- **R3.1** Ur Plug reads `<installUrl>icon.png`. A PNG at or under the size cap is shown on the card. When that read fails for any reason and the install URL is `https://github.com/<owner>/<repo>/releases/...`, it reads the repo's own `icon.png` from `https://raw.githubusercontent.com/<owner>/<repo>/HEAD/icon.png` through the same capped read. Any other install URL gets no fallback.
- **R3.2** With no icon (404, not a PNG, too big, no network), the card shows a lettered tile: the first letter of the name after "RoRoRo " and "Ur ", on the theme's cyan-to-magenta pair.

### R4. Install through RoRoRo

- **R4.1** The Install button calls `RequestInstall` with the catalog row's `installUrl`, unchanged.
- **R4.2** While one request is open, every Install button is disabled. RoRoRo shows one consent sheet at a time.
- **R4.3** When the call returns, the card shows the outcome:

  | Outcome | Card text |
  |---|---|
  | `installed` | Installed. Start it from RoRoRo's Plugins window. |
  | `declined` | Not installed. You closed RoRoRo's consent sheet. |
  | `already-installed` | Already installed. Updates come through RoRoRo's Plugins window. |
  | `needs-newer-rororo` | Needs a newer RoRoRo. Update RoRoRo, then try again. |
  | `failed` | Not installed. RoRoRo said: <detail> |
  | anything else | Not installed. RoRoRo answered "<outcome>". |

- **R4.4** Nothing on a card says whether a plugin is installed before a click (the owner's ruling, 2026-12-15).
- **R4.5** If RoRoRo is not running, the window still shows the catalog. Each Install button is disabled, and one line says "Open Ur Plug from RoRoRo to install plugins."
- **R4.6** If RoRoRo refuses the call because the capability is off, the card says "RoRoRo has not let Ur Plug ask for installs. Turn it on in RoRoRo's Plugins window."
- **R4.7** If the connection to RoRoRo drops during a request, the card says "Lost RoRoRo before it answered. Check RoRoRo's Plugins window." Ur Plug does not try again on its own.

### R5. Ur Plug's own rules

- **R5.1** `manifest.json` declares one capability, `host.commands.request-install`, and `minHostVersion` `1.45.0.0`. A test fails on any other capability.
- **R5.2** Ur Plug never writes to RoRoRo's plugins folder, never downloads `plugin.zip` and never runs another plugin's file. A fence test fails on a reference to `plugin.zip`, to `Process.Start`, or to a plugins folder path in the source.
- **R5.3** Ur Plug sends no cookie and keeps none: `UseCookies=false`. It follows at most 5 redirects and refuses a final address that is not `https`. Each body has a size cap: catalog 256 KB, manifest 64 KB, icon 512 KB. Its User-Agent is `RoRoRo-UrPlug/<version>`.
- **R5.4** Ur Plug reads nothing about accounts and stores nothing on disk in 0.1.0.
- **R5.5** Every window follows RoRoRo's theme through `GetTheme` and `SubscribeThemeChanged`, with RoRoRo's Brand palette when RoRoRo is not running. No stock `MessageBox`.

### R6. Release

- **R6.1** A `v*` tag builds `plugin.zip`, `manifest.sha256`, `manifest.json` and `icon.png`, and attaches all four to a GitHub release. The tag must match `manifest.json`'s version, and a full release needs a dated CHANGELOG entry.
- **R6.2** The tests run before anything is built or published.

## Not in 0.1.0

- Installed or update state before a click (needs a new host RPC).
- Updating or removing other plugins from Ur Plug (RoRoRo's Plugins window does that).
- Pasted links or listings from outside RoRoRo's catalog.
- Languages other than English. RoRoRo's consent sheet, which is the decision, is already localized.
- The catalog row in ROROROblox, `icon.png` in the five sibling releases, the tag and release, and the live install proof. Each needs the owner's word.
