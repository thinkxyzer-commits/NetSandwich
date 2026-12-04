param([switch]$AppOnly, [string]$InnoCompiler)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$exe = Join-Path $dist 'NetSandwich.exe'
& "$framework\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ "/out:$exe" `
    "/win32icon:$PSScriptRoot\assets\logo.ico" "/r:$framework\WPF\UIAutomationClient.dll" `
    "/r:$framework\WPF\UIAutomationTypes.dll" "/r:$framework\WPF\WindowsBase.dll" `
    "$PSScriptRoot\src\NetSandwich.cs"
if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
if ($AppOnly) { return }
if (!$InnoCompiler) {
    $InnoCompiler = @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (!$InnoCompiler) { throw 'Install Inno Setup 6 or pass -InnoCompiler.' }
& $InnoCompiler "$PSScriptRoot\installer.iss"
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }

