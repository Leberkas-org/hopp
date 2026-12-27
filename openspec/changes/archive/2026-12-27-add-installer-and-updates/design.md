# Design

## Context

See proposal.md for motivation. Hopp is a Native AOT console program without a window (`Hopp.exe` plus three native DLLs, about 40 MB). Settings and log are in `%LOCALAPPDATA%\Hopp`. A second start does not run a second monitor but opens the flyout of the first.

Checked on 2026-12-27: Velopack 1.2.161 has no package dependencies on .NET 10, and its .NET 10 build is marked AOT-compatible. Its docs do not mention AOT. Confirmed the same day with a separate test copy: AOT build without warnings, installing, updating by itself, updating at start, a damaged update package, uninstalling. All without admin rights or a visible window.

## Goals / Non-Goals

**Goals:**
- One tag push is all it takes to ship a version.
- No server, account or token on the user's side.

**Non-Goals:**
- Code signing. It needs a paid certificate or a signing service.
- Beta channels, and going back to an older version from within the app.
- Installing the A50 reconnect task, which needs admin rights.

## Decisions

**Velopack for installer and updates.** It covers installer, delta packages, the GitHub release feed and restarting. Alternatives: MSIX needs a trusted signature. Inno Setup plus own update code means writing the riskiest part by hand. A zip leaves updates to the user.

**Package ID `HoppApp`, title `Hopp`.** Velopack installs to `%LOCALAPPDATA%\<package ID>` and deletes that folder when uninstalling. With the ID `Hopp` that would be the settings folder. The ID cannot be changed later without losing the update path.

**Velopack runs first in `Main`, automatic apply is off.** `VelopackApp.Build()...Run()` has to handle its hook arguments before Hopp reads its own. Its default of applying waiting updates at every start is turned off (`SetAutoApplyOnStartup(false)`): a second start or `--once` would otherwise restart the running monitor in the middle of a game. Hopp applies a waiting update itself, after it has become the single instance.

**Updater beside the actors, decision on the UI thread.** An updater class checks and downloads. Headset state and flyout visibility are both already known on the UI thread, so the check whether a restart is allowed happens there. While an update is waiting, it looks every 10 seconds and installs once the headset has been not in use and the flyout closed for a full minute. Restarting right away could end Hopp before it has switched the output or while it still retries a missing device (up to 50 seconds). To install, Hopp calls `WaitExitThenApplyUpdates` in silent mode with restart and then shuts down normally, so the taskbar icon is removed cleanly.

**Internal argument `--after-update`.** Hopp sets the output at program start, which would overwrite a choice made by hand each time an update restarts it. Two values:

| Argument | Used when | Output at start | Waiting update |
|---|---|---|---|
| `--after-update keep` | a running program updated itself | starts as if "not in use" was already handled | left until the next daily check |
| `--after-update switch` | a waiting update was installed at start | as usual | left until the next daily check |

"Not in use" is the right starting value for `keep`, because Hopp only restarts in that state. Leaving a waiting update alone after both prevents a restart loop when installing fails.

**Autostart through the `Run` key of the current user.** It needs no admin rights and Windows lists it in the settings under autostart. The entry points to the running exe. For an installed copy that is `HoppApp\current\Hopp.exe`, a path that stays the same across updates. The switch reads the actual registry value instead of storing its own setting. Changing it also deletes the old scheduled task `Hopp`. The uninstall hook removes the entry. Alternative: a startup shortcut created by Velopack would be on for everyone from the start and its shortcut code is documented as legacy.

**Installer file name.** `HoppApp-win-Setup.exe`, reachable through `releases/latest/download/HoppApp-win-Setup.exe`.

**Release workflow.** `.github/workflows/release.yml` runs on tags `v*.*.*` on a Windows runner: test, `publish.ps1` with the version from the tag, fetch the previous release for the delta, pack, upload and publish. The `vpk` version is pinned to the same version as the library. The workflow only gets write access to repository contents.

## Risks / Trade-offs

- [Velopack or a hook fails under AOT] → first task is a test build with install, update and uninstall. If it fails, stop and revisit this design.
- [Unsigned installer, SmartScreen warns] → the project page explains it. Signing can be added later in the pack step.
- [Anyone who can push a version tag ships code to every installed copy, without a click] → a repository admin restricts creating `v*` tags with a repository ruleset.
- [A broken release reaches everyone within a day] → tests gate the release. The fix is a higher version, since installed copies do not go back.
- [A headset that is never "not in use", or a PC without a station] → the update waits for the next start.
- [Windows can disable an autostart entry in Task Manager without removing it] → the switch then still shows "on". Accepted.

## Migration Plan

1. Push `main` to the still empty repository `Leberkas-org/hopp`.
2. A repository admin adds the tag ruleset.
3. Push `v1.0.0`, install it on a PC with a self-built copy, turn the switch on and check that the old task is gone.
4. Push `v1.0.1` to test the update between two real releases.

Rollback: delete the bad release so nobody else gets it, then publish a higher version.

## Open Questions

- The repository has no license, and the installer ships third-party libraries whose licenses ask for a notice. Settle both before the first public release. It does not affect the design.
