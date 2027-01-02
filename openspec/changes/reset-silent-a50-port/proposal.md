# Proposal

## Why

After a PC start the A50 station sometimes stays silent until the user disconnects and connects its USB cable. A reset of the USB port has the same effect, but Windows only permits it with admin rights. The change `recover-silent-a50-without-admin` removed the earlier reset, because installed copies never had it and because a question for admin rights in normal use is not acceptable. A choice of the user that Windows confirms one time solves both problems.

## What Changes

- The flyout offers a switch to reconnect a silent A50 station. It is off until the user turns it on. Hopp shows it only when it finds an A50 station.
- When the user turns the switch on, Windows asks one time for admin rights. Hopp then installs a copy of itself and a scheduled task.
- When the two recovery steps without admin rights fail, Hopp starts the task. The task resets the USB port of the station.
- When the user turns the switch off or uninstalls Hopp, Windows asks again and Hopp removes the task and the copy.

Without the switch, nothing changes. Hopp and its installer still run without admin rights.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `headset-status`: an optional reset of the USB port before the request to the user
- `app-settings`: the switch for the reset
- `installation`: removal of the task and the copy

## Impact

- Code: `Station/StationReset.cs` (new), `Station/StationActor.cs`, `Ui/FlyoutWindow.cs`, `App.cs`, `Program.cs` and the actor tests.
- PCs with the reset have the folder `C:\Program Files\Hopp station reset` and the task `Hopp station reset`.
- No new dependency and no change to the installer.
