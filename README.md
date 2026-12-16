# RoRoRo Ur Plug

Ur Plug is a storefront for RoRoRo's plugins. It lists the plugins in RoRoRo's catalog, shows what each one asks for, says when one needs a newer RoRoRo than yours, and hands the install to RoRoRo. RoRoRo does every install through its own consent sheet, so nothing installs without your click there.

A card shows the plugin's icon, name, description and capabilities. When a plugin needs a newer RoRoRo than the one you run, the card says so and its Install stays off until you update. The 626 Labs plugin icons follow RoRoRo's theme; icons from other publishers are shown as they came.

## What it will not do

These four are principles, and tests hold them.

- It never installs, updates or removes anything itself. Removing a plugin stays in RoRoRo's Plugins window.
- It lists only the plugins in RoRoRo's catalog. No pasted links, no third-party listings.
- It shows each plugin's own words. No ratings, no download counts, no featured slot.
- It asks for one capability and nothing more. No account reads, no launches.

## Requirements

RoRoRo 1.45 or newer.

## Install

Paste this link into the plugin install box in RoRoRo:

```
https://github.com/estevanhernandez-stack-ed/rororo-ur-plug/releases/latest/download/
```

Once Ur Plug is in RoRoRo's catalog, you can install it from there instead.

## What it asks for

One capability, `host.commands.request-install`. RoRoRo's consent sheet words it this way:

> Ask RoRoRo to install other plugins. RoRoRo shows you its own consent sheet for each one, and nothing installs without your click.

## What it reads over the network

- The plugin catalog from RoRoRo's latest release.
- Each listed plugin's `manifest.json` and `icon.png` on GitHub. When a release has no `icon.png`, the repo's own `icon.png` from raw.githubusercontent.com.

It sends no cookies and nothing about your accounts. It stores nothing on disk.

## Build and test

```powershell
dotnet build Ur-Plug.csproj -c Release
dotnet test tests/Ur-Plug.Tests/Ur-Plug.Tests.csproj -c Release -p:StandaloneTestsOnly=true
dotnet test tests/Ur-Plug.Tests/Ur-Plug.Tests.csproj -c Release   # needs ROROROblox beside this repo, or ROROROBLOX_DIR
pwsh build/build-plugin.ps1                                       # writes artifacts/
```

## License

Apache License 2.0. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
