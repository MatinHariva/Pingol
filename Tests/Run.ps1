[CmdletBinding()]
param([switch]$Integration)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $assembly = (Resolve-Path 'bin\Release\Pingol.exe').Path
    foreach ($suite in 'PingolTests','GlassTests') {
        $dest = Join-Path $PWD.Path "bin\QA\$suite"
        New-Item -ItemType Directory -Force -Path $dest | Out-Null
        Copy-Item -LiteralPath $assembly, "$assembly.config" -Destination $dest -Force
        $exe = Join-Path $dest 'PingolTests.exe'
        $source = (Resolve-Path "Tests\$suite.cs").Path
        & $compiler /nologo /codepage:65001 "/out:$exe" "/reference:$assembly" $source
        if ($LASTEXITCODE -ne 0) { throw "Compile failed for $suite" }
        if ($Integration -and $suite -eq 'GlassTests') { & $exe --integration } else { & $exe }
        if ($LASTEXITCODE -ne 0) { throw "Tests failed for $suite" }
    }
} finally {
    Pop-Location
}
