# Baut das Programm nach .\publish. Braucht das .NET 10 SDK und die C++-Buildtools von Visual Studio.
param([string]$Version = '0.0.0')

$ErrorActionPreference = 'Stop'
# Ein laufendes Programm sperrt seine eigene Datei.
if (Test-Path "$PSScriptRoot\publish\Hopp.exe") { & "$PSScriptRoot\publish\Hopp.exe" --stop; Start-Sleep 1 }
# Der Linker wird ueber vswhere.exe gesucht, das nicht im Suchpfad liegt.
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
dotnet publish "$PSScriptRoot\src\Hopp" -c Release -r win-x64 -o "$PSScriptRoot\publish" -p:DebugType=none -p:Version=$Version
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Remove-Item "$PSScriptRoot\publish\*.pdb"
