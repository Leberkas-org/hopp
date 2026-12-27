# Tasks

## 1. AOT test build

- [x] 1.1 Add Velopack and call it first in `Main` with automatic apply off; verify `publish.ps1` finishes without AOT or trim warnings
- [x] 1.2 Pack two local versions with `vpk` as `HoppApp`, install the first, update to the second from a local folder and uninstall; verify each step works without admin rights, no console window appears, and note the exact name of the installer file in design.md. Stop here if this fails

## 2. Installation

- [x] 2.1 Let `publish.ps1` take a version and write it to the log at program start; verify the log names the version given
- [x] 2.2 Open the flyout on the first run after installation; verify it opens once and not on the next start
- [x] 2.3 Verify settings from a self-built copy are used after installing and are still there after uninstalling and reinstalling

## 3. Start with Windows

- [x] 3.1 Add a class that reads, sets and removes the `Run` entry and deletes the old task `Hopp`; verify with tests against a separate registry key, including a failed change
- [x] 3.2 Add the switch "Mit Windows starten" to the flyout; verify it is off at first, follows the registry value and works in the light and dark theme
- [x] 3.3 Remove the entry in the uninstall hook; verify it is gone after uninstalling
- [x] 3.4 Delete `install-autostart.ps1`; verify nothing in the repository refers to it except the archive

## 4. Automatic updates

- [x] 4.1 Add the updater with a check at start and once a day, download in the background and logging of failures; verify with tests using a fake update source, including no internet and a copy that is not installed
- [x] 4.2 Allow the restart only when the headset is not in use and the flyout is closed; verify with tests for in use, unknown, flyout open, and the change to allowed
- [x] 4.3 Add `--after-update keep` and `switch`; verify with actor tests that `keep` leaves the output alone while not in use and switches when the headset is in use
- [x] 4.4 Install a waiting update at start after becoming the single instance; verify a second start and `--once` leave the running program alone
- [x] 4.5 Verify a failed installation does not lead to a second attempt before the next daily check or start

## 5. Release

- [x] 5.1 Add `.github/workflows/release.yml` for tags `v*.*.*`; verify the steps up to packing run locally with the same commands
- [x] 5.2 Change the README setup section to installing, keep building in one line and update the removal section; verify the described steps match the program
