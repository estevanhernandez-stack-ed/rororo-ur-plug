# Changelog

## 0.1.1 (2026-12-15)

- Shows each plugin's icon from its repo when the release has none, so cards no longer fall back to a lettered tile.
- Opens the list at the top.
- Draws a slim scrollbar in the RoRoRo theme.

## 0.1.0 (2026-12-15)

- Lists the plugins in RoRoRo's catalog, one card each, with the plugin's own icon, name and description.
- Shows each plugin's capabilities in RoRoRo's consent-sheet wording.
- Installs through RoRoRo: the Install button calls RequestInstall, and RoRoRo shows its own consent sheet.
- Follows the RoRoRo theme.
- Has its own icon in the RoRoRo plugin family shape: a plug on a slab with cyan and magenta sides.
- Asks for one capability, `host.commands.request-install`. Reads no accounts and launches nothing.
- Reads only the catalog and each plugin's `manifest.json` and `icon.png` on GitHub. No cookies, nothing stored on disk.
