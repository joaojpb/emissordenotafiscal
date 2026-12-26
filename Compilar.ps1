$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Compilador .NET Framework não encontrado.' }
$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$source = Join-Path $PSScriptRoot 'src\Emissor.cs'
$output = Join-Path $bin 'EmissorNfse.exe'
& $compiler /nologo /target:winexe "/out:$output" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Security.dll /r:System.Runtime.Serialization.dll /r:System.Core.dll $source
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação: $LASTEXITCODE" }
Write-Host "Executável criado em $output"
