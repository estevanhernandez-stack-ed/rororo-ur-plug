# Process Notes

## /scope

Run 2026-12-15 from a ROROROblox session (Dunder), right after RoRoRo 1.45 shipped. The owner named the idea himself: "the first plugin we can do is the plugin store plugin", the library plugin from issue #362, picked as the first real proof of 1.45's RequestInstall and plugin update path. Profile: Architect persona, builder mode, fully autonomous, so beats the issue and the sibling repos already answered were stated as assumptions, not asked.

- **How the idea evolved:** from #362's "library plugin" to a storefront. The owner chose "a storefront with icons, descriptions and what each asks for" over a plain list.
- **Research that changed the scope:** every plugin publishes `manifest.json` at its install link, with its capabilities, so the "what it asks for" list is readable. No plugin publishes `icon.png` as a release asset (5 of 5 returned 404), so icons need a one-line release change per repo, with a lettered tile meanwhile. The contract has no call that lists installed plugins.
- **Rulings:** ship on 1.45, installed state after the click (not a 1.46 host call). Name: Ur Plug (the owner's own, over Library, Shelf and Market; "Store" kept out to avoid reading as a second store under policy 10.2.2). The four principled cuts proposed by the agent: the owner said "those four hold".
- **Active shaping:** the owner drove the two product calls (storefront, name) and took the agent's recommendations on catalog source and icons without pushback.
- **Deepening rounds:** none. The owner asked for the doc after the cuts.
- **Not run:** `/onboard` in this folder. There is no `docs/builder-profile.md` here; the global builder profile was read instead.
