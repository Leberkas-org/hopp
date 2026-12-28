# Proposal

## Why

After a PC restart the A50 station sometimes stays silent. Hopp then resets its USB port through a scheduled task with admin rights, which only exists if someone runs a script from the repository. Installed copies never have it, so recovery fails there with nothing but a log line. Asking for admin rights in the middle of normal use is not acceptable either.

## What Changes

- Hopp tries to wake a silent A50 station with normal user rights: first it opens the connection again, then it sends the battery request over a different USB route.
- If both fail, the flyout asks the user to unplug the station's USB cable briefly and plug it back in.
- Hopp logs what it saw and what each step did, so that a real case can be analysed afterwards from the log alone.
- Waking the PC from sleep no longer counts as silence of the station.
- **BREAKING**: Hopp no longer resets the USB port and no longer uses the task `Reconnect A50 station`. `install-reconnect.ps1` and `reconnect-station.ps1` are removed.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `headset-status`: recovery of a silent A50 station without admin rights, a request to the user as the last step, diagnostic logging, and sleep not counting as silence

## Impact

- Code: `Station/StationActor.cs`, `Station/HidStation.cs`, the `IStation` interface, `Headsets/HeadsetProtocol.cs`, `Headsets/A50Protocol.cs`, `App.cs`, and the actor tests with their fakes. `Station/StationReset.cs` is removed.
- The flyout needs no new element, it already shows the reason for an unknown state.
- PCs where the old script was run keep an unused task and the folder `C:\Program Files\A50astro` until someone removes them with admin rights.
- No new dependency, no change to the installer.
