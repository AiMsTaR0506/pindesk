$ErrorActionPreference = 'Stop'
$dir = $PSScriptRoot
if (-not $dir) { $dir = Split-Path -Parent $MyInvocation.MyCommand.Path }
Set-Location $dir

# exe name built from code points to keep this script pure ASCII:
# U+684C U+9762 U+9489 U+677F = the Chinese app name
$exeName = (-join (@(0x684C,0x9762,0x9489,0x677F) | ForEach-Object { [char]$_ })) + '.exe'
$procName = [IO.Path]::GetFileNameWithoutExtension($exeName)

Write-Host '[1/3] Stopping running app...'
Get-Process -Name $procName -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 900

Write-Host '[2/3] Compiling...'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }

& $csc /nologo /codepage:65001 /target:winexe /platform:anycpu "/out:$exeName" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll 'Program.cs'
if ($LASTEXITCODE -ne 0) {
    Write-Host ''
    Write-Host 'BUILD FAILED. Copy the error text above and send it back.' -ForegroundColor Red
    Read-Host 'Press Enter to close'
    exit 1
}

Write-Host '[3/3] Starting...'
Start-Process (Join-Path $dir $exeName)
Write-Host 'BUILD OK, app started.' -ForegroundColor Green
Start-Sleep -Seconds 1
