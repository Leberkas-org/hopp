<img src="assets/hopp.svg" width="72" alt="">

# Hopp

[![Release](https://img.shields.io/github/v/release/Leberkas-org/hopp)](https://github.com/Leberkas-org/hopp/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Leberkas-org/hopp/total)](https://github.com/Leberkas-org/hopp/releases)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078D4)](#install)
[![License: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE.txt)
[![Homepage](https://img.shields.io/badge/homepage-Hopp-0078D4)](https://leberkas-org.github.io/hopp/)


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

## Uninstall

Uninstall Hopp in the Windows settings under Apps, then delete the folder `%LOCALAPPDATA%\Hopp`.

## Command line and log

`Hopp.exe --once` queries the state once, `--stop` exits the program. The log is in `%LOCALAPPDATA%\Hopp\Hopp.log`.

## Build it yourself

`publish.ps1` builds into `publish`. It needs the .NET 10 SDK and the Visual Studio Build Tools with C++.

## Notes

The USB protocol comes from the documentation of [HeadsetControl](https://github.com/Sapd/HeadsetControl). Unofficial project, not affiliated with Logitech, Astro or SteelSeries.

## License

Copyright (C) 2026 Christian Dirnhofer and tomalf1985. Licensed under the [AGPL-3.0](LICENSE.txt) (AGPL-3.0-only).
