<img src="assets/hopp.svg" width="72" alt="">

# Hopp

[Projektseite mit Vorführung](https://leberkas-org.github.io/hopp/)

Schaltet unter Windows die Tonausgabe um, je nachdem ob das Headset benutzt wird, und zeigt dabei den Akkustand in der Taskleiste.

| Headset | in Benutzung | nicht in Benutzung |
|---|---|---|
| Astro A50 (Gen 5) | draußen | in der Ladestation |
| SteelSeries Arctis Nova Pro Wireless | eingeschaltet | ausgeschaltet |

Ein Klick auf das Symbol (ab 20 % rot) öffnet die Auswahl der Tonausgaben, auf Wunsch auch für Anrufe. Zeigt Windows es nur im Menü `^` an, das Symbol einmal in die Taskleiste ziehen. G HUB oder SteelSeries GG sind nicht nötig.

## Voraussetzungen

Windows 11

## Einrichten

[Hopp herunterladen](https://github.com/Leberkas-org/hopp/releases/latest/download/HoppApp-win-Setup.exe), starten, die beiden Tonausgaben wählen und `Mit Windows starten` einschalten. Updates kommen automatisch.

Nur für das A50: automatisches Neuverbinden, falls die Station nach einem PC-Neustart nicht antwortet. Dafür dieses Projekt herunterladen und im Projektordner in PowerShell als Administrator ausführen:

```powershell
powershell -ExecutionPolicy Bypass -File .\install-reconnect.ps1 -User "$env:USERDOMAIN\$env:USERNAME" -ResultFile "$env:TEMP\a50-install.txt"
```

`Hopp.exe --once` fragt den Zustand einmal ab, `--stop` beendet das Programm. Was es macht, steht in `%LOCALAPPDATA%\Hopp\Hopp.log`.

## Entfernen

Hopp in den Windows-Einstellungen unter Apps deinstallieren. Danach die Aufgabe `A50 Station neu verbinden` in der Aufgabenplanung und die Ordner `%LOCALAPPDATA%\Hopp` und `C:\Program Files\A50astro` löschen.

## Selbst bauen

`publish.ps1` baut nach `publish`. Nötig sind das .NET 10 SDK und die Visual Studio Build Tools mit C++.

## Hinweise

Das USB-Protokoll stammt aus der Dokumentation von [HeadsetControl](https://github.com/Sapd/HeadsetControl). Inoffizielles Projekt, nicht mit Logitech, Astro oder SteelSeries verbunden.
