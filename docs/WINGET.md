# WinGet distribution (alternative or addition to the Store)

Command Palette can install extensions straight from WinGet: its built-in **Search WinGet**
command finds packages tagged `windows-commandpalette-extension`. This path needs no Partner
Center account, but it does need an installer and a pull request to
`microsoft/winget-pkgs` for each release.

Source: Microsoft Learn, "Publish your Command Palette extension to WinGet" (April 2026).

## What changes from the Store build

| | Store (MSIX) | WinGet (installer) |
|---|---|---|
| Package type | MSIX, identity from Partner Center | `WindowsPackageType=None`, self-contained `.exe` |
| Registration | `Package.appxmanifest` `comServer` + `appExtension` | Installer writes `HKCU\Software\Classes\CLSID\{CLSID}\LocalServer32` |
| Signing | Store re-signs uploads | Unsigned works; signing avoids SmartScreen warnings |
| Updates | Store updates automatically | New manifest PR per release (`wingetcreate update`) |

The CLSID must stay `3ccae5b0-6a8e-4a44-98f7-d5a7b7bcbb43` (the one in
`Package.appxmanifest`), so both channels register the same extension.

## Steps (not done yet)

1. Add an Inno Setup script (`installer/DevLaunchpad.iss`) that installs the self-contained
   `win-x64` and `win-arm64` publish output per user and writes the CLSID registry key.
2. Add a release workflow that builds both installers on a version tag and attaches them to
   the GitHub release.
3. First submission is manual: `wingetcreate new <installer-url>`, then add the tag
   `windows-commandpalette-extension` to the locale manifest before opening the PR.
4. Later releases: `wingetcreate update EricSanacore.DevLaunchpad -u <urls> -v <version> --submit`
   can run from the release workflow with a GitHub token secret.

## Command Palette Extension Gallery

Once the extension is installable from the Store or WinGet, it can be listed in the gallery
inside Command Palette by opening a pull request to `microsoft/CmdPal-Extensions` with the
extension's metadata. Deep links use `x-cmdpal://extensions/gallery/{id}`.
