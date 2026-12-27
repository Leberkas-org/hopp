<img src="assets/hopp.svg" width="72" alt="">

# Hopp

[Project page with demo](https://leberkas-org.github.io/hopp/)

Switches the Windows audio output depending on whether the headset is in use, and shows its battery level in the taskbar.

Supported headsets:

- Astro A50 (Gen 5)
- SteelSeries Arctis Nova Pro Wireless

Click the icon (red at 20% or less) to choose the audio outputs, separately for calls if you like. If Windows only shows it in the `^` menu, drag it to the taskbar once. G HUB and SteelSeries GG are not needed.

## Install

Requires Windows 11.

1. [Download Hopp](https://github.com/Leberkas-org/hopp/releases/latest/download/HoppApp-win-Setup.exe) and run it.
2. Choose your two audio outputs.
3. Turn on `Start with Windows`.

Updates are automatic.

### A50 not detected after a restart?

Hopp can reconnect the station by itself. This needs a one-time setup:

1. [Download the project](https://github.com/Leberkas-org/hopp/archive/refs/heads/main.zip) and extract it.
2. Open PowerShell as administrator in the extracted folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\install-reconnect.ps1
```

## Uninstall

Uninstall Hopp in the Windows settings under Apps. Then delete the task `Reconnect A50 station` in Task Scheduler and the folders `%LOCALAPPDATA%\Hopp` and `C:\Program Files\A50astro`.

## Command line and log

`Hopp.exe --once` queries the state once, `--stop` exits the program. The log is in `%LOCALAPPDATA%\Hopp\Hopp.log`.

## Build it yourself

`publish.ps1` builds into `publish`. It needs the .NET 10 SDK and the Visual Studio Build Tools with C++.

## Notes

The USB protocol comes from the documentation of [HeadsetControl](https://github.com/Sapd/HeadsetControl). Unofficial project, not affiliated with Logitech, Astro or SteelSeries.
