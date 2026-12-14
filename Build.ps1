[CmdletBinding()]
param([string]$MSBuild = 'msbuild.exe', [string]$ISCC = 'ISCC.exe', [switch]$Setup)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & .\Tests\Attribution.ps1
    & $MSBuild Pingol.sln /nologo /t:Rebuild /p:Configuration=Release /verbosity:minimal
    if ($LASTEXITCODE -ne 0) { throw 'MSBuild failed' }
    & .\Tests\Run.ps1
    if ($Setup) {
        & $ISCC 'Installer\Pingol.iss'
        if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }
        Get-FileHash 'dist\Pingol-01-Setup.exe' -Algorithm SHA256
    }
    Get-FileHash 'bin\Release\Pingol.exe' -Algorithm SHA256
} finally {
    Pop-Location
}
