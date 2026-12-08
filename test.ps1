$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force tests/output | Out-Null
& $compiler /nologo /target:exe /utf8output /codepage:65001 /out:tests\output\ModelTests.exe /reference:System.Web.Extensions.dll src\Model.cs src\Storage.cs src\Finance.cs tests\ModelTests.cs
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
& ./tests/output/ModelTests.exe
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
