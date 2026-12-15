# RoRoRo Ur Plug

## Idea

A storefront for RoRoRo's plugins, inside the app. Ur Plug shows every plugin in RoRoRo's catalog as a card. Each card has the plugin's icon, its description and the list of what it asks for. A click on Install hands the plugin's link to RoRoRo, and RoRoRo does the rest: its own consent sheet, the download, the hash check and the install. Ur Plug never installs anything itself.

## Who it's for

The Pet Sim 99 clan member who runs RoRoRo from the Microsoft Store and has never installed a plugin. The Store build has no plugin library: policy 10.2.2 keeps the catalog out of the packaged app. Today such a user finds plugins on a web page, copies a link and pastes it into RoRoRo. Ur Plug puts the catalog in a window they can browse and pick from, while RoRoRo keeps every install decision and the user's consent.

The second user is the release itself. Ur Plug is the first real proof of what RoRoRo 1.45 shipped tests-only:

- **RequestInstall.** Installing a plugin from Ur Plug is the first live call of the RPC.
- **The plugin update path.** When Ur Plug 0.1.1 ships, a RoRoRo 1.45 with Ur Plug 0.1.0 installed should show "Plugin update", ask through the consent sheet and swap the folder. That is the first real update through a built package.

## Inspiration & references

- **Issue #362** (ROROROblox): the plan, the RPC rules and the open questions this scope answers. <https://github.com/estevanhernandez-stack-ed/ROROROblox/issues/362>
- **RoRoRo 1.45 design, section 13 (RequestInstall):** `ROROROblox/docs/cart-runs/2026-12-11-plugin-update-notices/design.md`. The host reads `manifest.json`, checks the id and host version, shows the consent sheet, and downloads only after the click. Outcomes: `installed`, `declined`, `already-installed`, `needs-newer-rororo`, `failed`.
- **The catalog:** `plugins-catalog.json`, attached to every RoRoRo release. <https://github.com/estevanhernandez-stack-ed/ROROROblox/releases/latest/download/plugins-catalog.json> (fields: id, name, description, publisher, latestVersion, installUrl, minHostVersion).
- **Each plugin's manifest:** `<installUrl>manifest.json`. All 5 plugins publish it; it lists the capabilities (Ur Task 9, Ur MCP 6, Ur OCR 5, Ur AFK 4, Ur Score 2).
- **The web marketplace:** <https://626labs.dev/rororo-plugins.html>. Same catalog, in a browser.
- **The plugin contract:** NuGet `ROROROblox.PluginContract` 0.15.0 (published 2026-12-15), the first with `RequestInstall` and `host.commands.request-install`.
- **Sibling layout:** Ur Score (`Projects\Ur-Score`) and Ur Task (`Projects\rororo-ur-task`): WPF, `manifest.json`, `626labs.<id>`, publisher 626 Labs LLC, themed windows, release assets at `releases/latest/download/`.
- **Design energy:** the 626 Labs brand (`~/.claude/skills/626labs-design/`): navy base, cyan `#17d4fa` with magenta `#f22f89`, Space Grotesk display, Inter body. RoRoRo's theme reaches plugins through the theming RPCs. Every popup is themed: no stock MessageBox.

## Goals

- A clan member can browse every RoRoRo plugin and see what each one asks for before clicking anything.
- Installing feels like one decision: a click in Ur Plug, then RoRoRo's consent sheet.
- RequestInstall and the plugin update path are each proven once on a real build, and that proof is recorded in RoRoRo's ledger.

## What "done" looks like

- **Ur Plug 0.1.0** is on GitHub as a release with `manifest.json` (id `626labs.ur-plug`, display name "RoRoRo Ur Plug", capability `host.commands.request-install` only, `minHostVersion` 1.45.0.0) and the plugin zip.
- **The window:** one card per catalog plugin, showing the icon (a lettered tile when no `icon.png` is published), name, publisher, version, description, and the capability list in RoRoRo's consent-sheet words. Each card has an Install button.
- **After a click:** the card shows the outcome. Installed, Declined, Already installed, Needs a newer RoRoRo, or Failed with a short reason. Nothing is shown before the click about whether a plugin is installed.
- **It is listed in RoRoRo's catalog**, so RoRoRo's own Plugins window and the web page offer it too.
- **The proof, recorded:** one real install through RequestInstall from Ur Plug on a released RoRoRo 1.45, and, with 0.1.1, one real plugin update through RoRoRo's update path.

## What's explicitly cut

These four are principles, not MVP trims. They hold in later versions too.

- **Ur Plug never installs, updates or removes anything itself.** Every change goes through RequestInstall and RoRoRo's consent sheet. Removing a plugin stays in RoRoRo's Plugins window. *Why:* the host owns the plugins folder, the hash check and consent; a second path around them is the risk RequestInstall exists to remove.
- **It only lists plugins in RoRoRo's catalog.** No pasted links and no third-party listings. *Why:* a link from elsewhere still goes through RoRoRo's own install box, so Ur Plug never becomes a way around the host's front door.
- **It shows each plugin's own words.** No ratings, no download counts, no "featured" slot. *Why:* the descriptions and capability lists are the facts a user consents to; anything else is marketing inside a consent flow.
- **It asks for one capability, `host.commands.request-install`, and nothing more.** No account reads, no launches. *Why:* a storefront has no reason to know about anyone's accounts.

Also out of 0.1, as scope rather than principle:

- **Installed and update state before a click.** The contract has no call that lists installed plugins. Showing it up front would need a new host RPC in 1.46 and would make Ur Plug require 1.46. Ruled 2026-12-15: ship on 1.45, with the state shown after the click.
- **Updating other plugins from Ur Plug.** RoRoRo 1.45's own Plugins window and header button do that.

## Loose implementation notes

- **Catalog source:** `plugins-catalog.json` from RoRoRo's latest release. That is the file the sideload build already reads, so the app and Ur Plug share one source. One anonymous GET, cached for the session.
- **Capabilities:** one GET of each plugin's `manifest.json` (5 today), the same read RoRoRo makes. Show the capability ids in RoRoRo's consent-sheet wording; mirror the host's strings or carry a small table, decided in /spec.
- **Icons:** attach `icon.png` to each plugin's next release (a one-line change in each repo's release step). Until a plugin does, Ur Plug draws a lettered tile. Bundling icons in Ur Plug is rejected: a new plugin's icon would need an Ur Plug release.
- **Network:** a typed HttpClient with `UseCookies=false`, no redirects beyond GitHub's `latest/download`, a size cap on each body, and User-Agent `RoRoRo-UrPlug/<version>`. These are the host's rules for an anonymous client, adopted.
- **The release proof:** 0.1.0 first. Then 0.1.1 with a small visible change, so the update path has something real to move.
- **The catalog row:** RoRoRo's `docs/store/plugins-catalog.json` gets an Ur Plug row, which reaches users with the next RoRoRo release (the app reads the catalog from the latest release). Run `check-plugin-catalog-drift.ps1` before the next RoRoRo stamp: a plugin released after a stamp fails the tag.
- **Store reviewer:** Ur Plug is a plugin like the others (the owner, 2026-12-13). The 1.45 reviewer letter already names RequestInstall and its consent-first order.
