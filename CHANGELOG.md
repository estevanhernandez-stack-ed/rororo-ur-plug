# Changelog

## 0.2.0 (unreleased)

- A card now says when a plugin needs a newer RoRoRo than the one you run ("Needs RoRoRo 1.46 or newer. You have 1.45."), and its Install is off until you update. Nothing changes when Ur Plug cannot tell RoRoRo's version.
- The 626 Labs plugin icons on the cards follow RoRoRo's theme: the tile, the sides and the accents take the theme's colours; the white glyph stays. Icons from other publishers are shown as they came.
- Each card has a Source link that opens the plugin's GitHub repo in your browser. It opens only a `https://github.com/<owner>/<repo>` page, and only for a plugin whose install link is a GitHub release.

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
