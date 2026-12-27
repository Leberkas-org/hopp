# Proposal

## Why

Hopp can only be used by people who install the .NET SDK and C++ build tools and build it themselves. A ready-made installer that keeps itself up to date makes it usable for everyone else and gives the project page something to offer as a download.

## What Changes

- Hopp gets a Windows installer that needs no admin rights.
- Installed copies update themselves from the GitHub releases without any clicks. The restart waits until the headset is not in use and the flyout is closed.
- The flyout gets a switch "Mit Windows starten", off by default.
- Pushing a version tag such as `v1.0.0` tests, builds and publishes a release.
- After installation the flyout opens once, because the taskbar icon is easy to miss.
- **BREAKING**: `install-autostart.ps1` is removed. The switch replaces it and the scheduled task it created.

## Capabilities

### New Capabilities

- `installation`: installing and uninstalling Hopp, and publishing the installer for a version
- `automatic-updates`: finding, downloading and installing new versions without disturbing the user

### Modified Capabilities

- `app-settings`: adds the switch for starting with Windows
- `audio-switching`: a restart caused by an update does not count as a program start that sets the output

## Impact

- Code: `Program.cs`, `App.cs`, `HeadsetActor.cs`, `Ui/FlyoutWindow.cs`, a new updater and a new autostart class, `publish.ps1`.
- New dependency: Velopack (library in the app, `vpk` tool in the build).
- New workflow `.github/workflows/release.yml`.
- README setup steps change from building to installing.
- The A50 reconnect task still needs admin rights and stays a separate, optional script.
- The project page is a separate change, `add-github-page`, which links to this installer.
