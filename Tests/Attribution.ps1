$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $required = 'LICENSE','NOTICE','README.md','COPYRIGHT.md','AUTHORS.md','CONTRIBUTORS.md',
                'CONTRIBUTING.md','BRAND-POLICY.md','THIRD-PARTY-NOTICES.md','.github/CODEOWNERS',
                'Fonts/Inter-OFL.txt','Fonts/Vazirmatn-OFL.txt','Properties/AssemblyInfo.cs',
                'Installer/Pingol.iss','Locales/fa-IR.tsv','Resources/Pingol.ico'
    foreach ($item in $required) {
        if (!(Test-Path -LiteralPath $item -PathType Leaf) -or (Get-Item -LiteralPath $item).Length -eq 0) {
            throw "Required file missing or empty: $item"
        }
    }
    $original = '775AE719A63C30674BFFE68F13840C2D0EFB119A3B63307587AABBD448DB9FE3'
    if ((Get-FileHash LICENSE -Algorithm SHA256).Hash -ne $original) {
        throw 'Review upstream MIT text against PingoMeter LICENSE.txt including line endings'
    }
    foreach ($file in 'NOTICE','README.md','AUTHORS.md','COPYRIGHT.md','Properties/AssemblyInfo.cs','Installer/Pingol.iss','Pages.cs') {
        $content = Get-Content -LiteralPath $file -Encoding UTF8 -Raw
        foreach ($name in 'MatinHariva','mekabiz (Mahdi)','EFLFE','2017') {
            if (!$content.Contains($name)) {throw "$file needs attribution review for $name"}
        }
    }
    foreach ($file in 'NOTICE','Program.cs','Installer/Pingol.iss','README.md') {
        if (!(Get-Content $file -Raw).Contains('https://github.com/MatinHariva/Pingol')) {throw "Review project URL in $file"}
    }
    $allow = 'Inter-Bold.ttf','Inter-Medium.ttf','Inter-Regular.ttf','Inter-SemiBold.ttf','Vazirmatn-Bold.ttf'
    if (Compare-Object $allow @(Get-ChildItem Fonts -Filter *.ttf -File | ForEach-Object Name)) {throw 'Review font list and licenses'}
    foreach ($license in 'Fonts/Inter-OFL.txt','Fonts/Vazirmatn-OFL.txt') {
        if (!(Select-String -LiteralPath $license -Pattern 'SIL OPEN FONT LICENSE' -Quiet)) {throw "Missing OFL in $license"}
    }
    Write-Output 'PASS  upstream license, credits, project links and bundled font list'
} finally {
    Pop-Location
}
