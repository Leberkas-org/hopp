# Startet Hopp unsichtbar bei jeder Anmeldung und gleich jetzt. Ohne Administratorrechte ausfuehren.
$ErrorActionPreference = 'Stop'
$exe = "$PSScriptRoot\publish\Hopp.exe"
if (-not (Test-Path $exe)) { throw 'Zuerst publish.ps1 ausfuehren.' }

# Die alte Node-Fassung wuerde sonst gleichzeitig umschalten.
if (Get-ScheduledTask -TaskName 'A50 Ladestation' -ErrorAction SilentlyContinue) {
    Stop-ScheduledTask -TaskName 'A50 Ladestation'
    Disable-ScheduledTask -TaskName 'A50 Ladestation' | Out-Null
}

$action = New-ScheduledTaskAction -Execute $exe -WorkingDirectory "$PSScriptRoot\publish"
$trigger = New-ScheduledTaskTrigger -AtLogOn -User "$env:USERDOMAIN\$env:USERNAME"
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1)
Register-ScheduledTask -TaskName 'Hopp' -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null
Start-ScheduledTask -TaskName 'Hopp'
