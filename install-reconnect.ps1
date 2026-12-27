# Run once with administrator rights.
# Sets up the task "Reconnect A50 station". It only reconnects the USB port of the A50 station.
# The script is copied to "C:\Program Files" for this: only administrators can change it there,
# otherwise any program could gain administrator rights through a modified file.
param([string]$User = "$env:USERDOMAIN\$env:USERNAME", [string]$ResultFile)

$ErrorActionPreference = 'Stop'
try {
    $target = Join-Path $env:ProgramFiles 'A50astro'
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$PSScriptRoot\reconnect-station.ps1" $target -Force

    $powershell = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe"
    $action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\conhost.exe" `
        -Argument "--headless `"$powershell`" -NoProfile -ExecutionPolicy Bypass -File `"$target\reconnect-station.ps1`""
    $principal = New-ScheduledTaskPrincipal -UserId $User -LogonType Interactive -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -ExecutionTimeLimit (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName 'Reconnect A50 station' -Action $action -Principal $principal `
        -Settings $settings -Force -Description 'Reconnects the A50 base station when it stops answering.' | Out-Null
    'OK'
    if ($ResultFile) { 'OK' | Out-File $ResultFile -Encoding utf8 }
} catch {
    "ERROR: $_"
    if ($ResultFile) { "ERROR: $_" | Out-File $ResultFile -Encoding utf8 }
    exit 1
}
