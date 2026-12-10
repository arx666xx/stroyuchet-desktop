$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force release | Out-Null
& $compiler /nologo /target:winexe /optimize+ /utf8output /codepage:65001 /out:release\Stroyuchet.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /resource:src\demo.json,demo.json src\Model.cs src\Editor.cs src\MainWindow.cs src\Program.cs src\Storage.cs src\Finance.cs src\Updates.cs src\DesktopWindow.cs src\SoftButton.cs
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Write-Host 'Built release\Stroyuchet.exe'
