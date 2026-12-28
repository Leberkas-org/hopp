<img src="assets/hopp.svg" width="72" alt="">

# Hopp

[![Release](https://img.shields.io/github/v/release/Leberkas-org/hopp)](https://github.com/Leberkas-org/hopp/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Leberkas-org/hopp/total)](https://github.com/Leberkas-org/hopp/releases)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078D4)](#install)
[![License: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE.txt)
[![Homepage](https://img.shields.io/badge/homepage-Hopp-0078D4)](https://leberkas-org.github.io/hopp/)


Hopp switches the Windows audio output when you start or stop using your headset. It also shows the battery level in the taskbar.

Supported headsets:

- Astro A50 (Gen 5)
- SteelSeries Arctis Nova Pro Wireless

Click the icon to choose the audio outputs. You can choose separate audio outputs for calls. The icon is red at 20% or less. If Windows shows the icon only in the `^` menu, drag it to the taskbar. Hopp does not need G HUB or SteelSeries GG.

## Install

Requires Windows 11.

1. [Download Hopp](https://github.com/Leberkas-org/hopp/releases/latest/download/HoppApp-win-Setup.exe) and run it.
2. Choose your two audio outputs.
3. Turn on `Start with Windows`.

Updates are automatic.

## Uninstall

1. Uninstall Hopp in the Windows settings under Apps.
2. Delete the folder `%LOCALAPPDATA%\Hopp`.

## Command line and log

`Hopp.exe --once` queries the state one time. `Hopp.exe --stop` stops the program. The log is in `%LOCALAPPDATA%\Hopp\Hopp.log`.

## Build it yourself

`publish.ps1` builds into `publish`. It needs the .NET 10 SDK and the Visual Studio Build Tools with C++.

## Notes

The USB protocol comes from the documentation of [HeadsetControl](https://github.com/Sapd/HeadsetControl). This is an unofficial project. It has no affiliation with Logitech, Astro or SteelSeries.

## License

Copyright (C) 2026 Christian Dirnhofer and tomalf1985. Licensed under the [AGPL-3.0](LICENSE.txt) (AGPL-3.0-only).
