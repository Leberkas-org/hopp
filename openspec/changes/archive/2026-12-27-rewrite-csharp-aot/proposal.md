# Proposal

## Why

The tool needs Node.js plus two permanently running PowerShell processes and only supports the Astro A50 Gen 5. A single native C# program removes those runtimes and makes room for a second headset, the SteelSeries Arctis Nova Pro Wireless, which is used on another PC.

## What Changes

- **BREAKING**: The Node.js and PowerShell scripts are replaced by one natively compiled Windows program. The autostart task has to be set up again.
- The Arctis Nova Pro Wireless is supported. "Off" is treated like "in the dock", "on" like "out of the dock".
- The program uses whichever supported station is connected. Only one headset per PC is supported.
- The program is called Hopp and has its own logo.
- The outputs are chosen in a flyout above the taskbar instead of being edited in code.
- The Windows default device for calls can be switched separately from the sound.
- Everything else stays: switching only on state changes, battery in the taskbar (now as an icon next to the clock) with colour choice, automatic reconnect of a silent A50 station, single instance, log file.

## Capabilities

### New Capabilities

- `headset-status`: finding the station, reading use state and battery, recovering a silent station
- `audio-switching`: setting the Windows default output from the headset state
- `battery-display`: showing the battery level in the taskbar
- `app-settings`: choosing and storing output devices and display colour per PC
- `app-lifecycle`: single instance, one-time query, stopping, logging

### Modified Capabilities

None.

## Impact

- The old scripts move to `backup/`. Replaces `a50-dock.js`, `a50-status.ps1`, `a50-tray.ps1`, `set-audio.ps1`, `start.bat`, `stop.bat`. The reconnect scripts are ported or kept as a separate elevated task.
- New dependencies: .NET 10 SDK and C++ build tools (build only), Akka.NET 1.6 (pre-release), Avalonia 12.
- README setup steps change.
- G HUB and SteelSeries GG are not required, but GG may be running at the same time.
