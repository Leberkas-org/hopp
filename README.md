<img src="assets/hopp.svg" width="72" alt="">

# Hopp

Schaltet unter Windows die Tonausgabe um, je nachdem ob das Headset benutzt wird, und zeigt dabei den Akkustand in der Taskleiste.

| Headset | in Benutzung | nicht in Benutzung |
|---|---|---|
| Astro A50 (Gen 5) | draußen | in der Ladestation |
| SteelSeries Arctis Nova Pro Wireless | eingeschaltet | ausgeschaltet |

Ein Klick auf das Symbol (ab 20 % rot) öffnet die Auswahl der Tonausgaben, auf Wunsch auch für Anrufe. Zeigt Windows es nur im Menü `^` an, das Symbol einmal in die Taskleiste ziehen. G HUB oder SteelSeries GG sind nicht nötig.

## Voraussetzungen

- Windows 11
- Zum Bauen: .NET 10 SDK und Visual Studio Build Tools mit C++

## Einrichten

Die Befehle in PowerShell im Projektordner ausführen.

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1
powershell -ExecutionPolicy Bypass -File .\install-autostart.ps1
```

Danach `publish\Hopp.exe` starten und die beiden Tonausgaben wählen.

Nur für das A50, als Administrator: automatisches Neuverbinden, falls die Station nach einem PC-Neustart nicht antwortet.

```powershell
powershell -ExecutionPolicy Bypass -File .\install-reconnect.ps1 -User "$env:USERDOMAIN\$env:USERNAME" -ResultFile "$env:TEMP\a50-install.txt"
```

`Hopp.exe --once` fragt den Zustand einmal ab, `--stop` beendet das Programm. Was es macht, steht in `%LOCALAPPDATA%\Hopp\Hopp.log`.

## Entfernen

Die Aufgaben `Hopp` und `A50 Station neu verbinden` in der Aufgabenplanung und die Ordner `%LOCALAPPDATA%\Hopp` und `C:\Program Files\A50astro` löschen.

## Hinweise

Das USB-Protokoll stammt aus der Dokumentation von [HeadsetControl](https://github.com/Sapd/HeadsetControl). Inoffizielles Projekt, nicht mit Logitech, Astro oder SteelSeries verbunden.
