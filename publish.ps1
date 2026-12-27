# Builds the program into .\publish. Needs the .NET 10 SDK and the C++ build tools of Visual Studio.
param([string]$Version = '0.0.0')

$ErrorActionPreference = 'Stop'
# A running program locks its own file.
if (Test-Path "$PSScriptRoot\publish\Hopp.exe") { & "$PSScriptRoot\publish\Hopp.exe" --stop; Start-Sleep 1 }
# The linker is found through vswhere.exe, which is not on the path.
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
dotnet publish "$PSScriptRoot\src\Hopp" -c Release -r win-x64 -o "$PSScriptRoot\publish" -p:DebugType=none -p:Version=$Version
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Remove-Item "$PSScriptRoot\publish\*.pdb"
