# Einmalig mit Administratorrechten ausfuehren.
# Legt die Aufgabe "A50 Station neu verbinden" an. Sie verbindet nur den USB-Anschluss der A50-Station neu.
# Das Skript wird dafuer nach "C:\Program Files" kopiert: Dort koennen es nur Administratoren aendern,
# sonst koennte jedes Programm ueber eine geaenderte Datei an Administratorrechte kommen.
param([Parameter(Mandatory)][string]$User, [Parameter(Mandatory)][string]$ResultFile)

$ErrorActionPreference = 'Stop'
try {
    $target = Join-Path $env:ProgramFiles 'A50astro'
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$PSScriptRoot\station-neu-verbinden.ps1" $target -Force

    $powershell = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\conhost.exe" `
        -Argument "--headless `"$powershell`" -NoProfile -ExecutionPolicy Bypass -File `"$target\station-neu-verbinden.ps1`""
    $principal = New-ScheduledTaskPrincipal -UserId $User -LogonType Interactive -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -ExecutionTimeLimit (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName 'A50 Station neu verbinden' -Action $action -Principal $principal `
        -Settings $settings -Force -Description 'Verbindet die A50-Ladestation neu, wenn sie nicht mehr antwortet.' | Out-Null
    'OK' | Out-File $ResultFile -Encoding utf8
} catch {
    "FEHLER: $_" | Out-File $ResultFile -Encoding utf8
    exit 1
}
