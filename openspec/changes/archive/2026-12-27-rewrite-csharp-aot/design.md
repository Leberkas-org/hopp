# Design

## Context

See proposal.md for motivation. Existing behaviour lives in `a50-dock.js` and the PowerShell scripts it starts. The A50 is on another PC, so its part cannot be tested on the PC that has the Nova.

Protocol facts, taken from HeadsetControl:

| | A50 Gen 5 | Nova Pro Wireless |
|---|---|---|
| USB ID, interface | `046d:0b1c`, 8 | `1038:12e0` or `1038:12e5`, 4 |
| Request | `02 0c 03 00 06 0c` | `06 b0` |
| Battery | byte 6, percent | byte 6, 0 to 8 |
| State | byte 8, not 0 = docked | byte 15, see below |

Measured on the Nova (`1038:12e0`, 2026-12-27, polled once per second, SteelSeries GG installed and running):

- On and off are both reported. Each change was visible a few seconds at most after the user reported it; the exact delay from the button press was not measured.
- Only the HID collection with usage page `ffc0` accepts the request (64-byte reports). The one with `ff00` rejects it.
- Replies start with `06 b0`. Other reports (`06 10`, probably answers to GG) arrive on the same handle.
- Battery reads 0 while off, so the state has to be checked first.
- Plugging or unplugging the cable while on changes the state directly between `08` and `04`, never through `01`.

| Byte 15 | Headset | Mapped to | Source |
|---|---|---|---|
| `01` | off, with or without cable | `NotInUse` | measured |
| `08` | on, no cable | `InUse` | measured |
| `04` | on, cable in, battery 8/8 | `InUse` | measured, not listed in HeadsetControl |
| `02` | charging by cable | `InUse` | HeadsetControl only, not seen because the battery was full |
| other | | `Unknown`, value is logged | |

## Goals / Non-Goals

**Goals:**
- One Native AOT program without a .NET, Node.js or PowerShell runtime.
- Adding a headset means adding one protocol implementation, nothing else.

**Non-Goals:**
- Two headsets on one PC.
- Other headset features (sidetone, equalizer, ChatMix).
- Platforms other than Windows 11.

## Decisions

**Shared state model.** Each protocol turns a report into `InUse(battery)`, `NotInUse` or `Unknown`. Audio and display only see this model. Nova cable states map to `InUse`, because the headset can be worn while charging.

**Akka.NET 1.6 beta, core package only.** One supervised actor owns the station connection, one the audio switching, one coordinates state. Supervision and timers replace the hand-written retry logic. Akka.Hosting is left out, since there is no dependency injection need. Alternative: channels and tasks. Decided after the AOT spike (Akka 1.6.0-beta10, Avalonia 12.2.2, .NET 10): actor timers, a transparent window and the generated COM audio list ran together, with no AOT warnings from the packages. The exe is about 21 MB plus 18 MB native DLLs.

**Avalonia 12 for display and settings.** It officially supports Native AOT. Alternatives: WinForms is not a safe AOT choice, plain Win32 means drawing text and menus by hand. Taskbar position, theme and icon size still need native calls. Avalonia owns the main thread; actors post to its dispatcher.

**Source-generated interop.** `LibraryImport` for Win32 and `GeneratedComInterface` for the audio interfaces, because `ComImport` does not work under Native AOT. `IPolicyConfig` stays undocumented, as today.

**HID through Win32 directly.** Device lookup uses the configuration manager API instead of `Get-PnpDevice`. No HID library is needed for one read and one write.

**Notification area icon, not a window over the taskbar.** The first version drew the level in a transparent window over the taskbar, like the old script. It vanished whenever the volume panel was open: Windows then lifts the taskbar above all normal windows. Measured on build 26300: raising the window again and making the taskbar its owner have no effect, and a child window in the taskbar is refused with access denied. A signed `uiAccess` program would work but needs a trusted certificate. The icon is drawn at the exact size Windows shows, so it stays sharp.

**One flyout instead of menu and window.** It opens above the taskbar from the icon or a second start, follows the taskbar theme and closes when it loses focus. The logo, turned upright, links the two outputs; its filled point marks the active one.

**Sound and calls are separate targets.** Windows keeps one default for console and multimedia and one for communications. Each target retries on its own, so a missing call device does not set the sound again. Calls are off by default, because Sonar uses a different device for them.

**Reconnect stays a separate elevated task.** The main program runs without admin rights. The elevated part stays in a folder only administrators can write to. It applies to the A50 only.

**Settings in a JSON file per user**, read with source-generated serialization.

## Risks / Trade-offs

- [Nova state `02` is unverified; it might also appear while the headset is off] → check once with a partly empty battery (task 8.1)
- [Akka 1.6 is a beta] → versions are pinned; only three actors depend on it
- [Nova replies are mixed with other reports] → accept only reports that match the battery request
- [Choosing the Nova directly bypasses Sonar] → the user picks the output, so a Sonar device can be chosen
- [The A50 cannot be tested on the Nova PC] → keep the old scripts until the A50 PC is verified

## Migration Plan

1. Build the new program next to the existing scripts.
2. Verify the Nova on this PC and the A50 on the other PC.
3. Point the autostart task at the new program, then delete the old scripts.

Rollback: point the autostart task back at `backup/a50-dock.js`.
