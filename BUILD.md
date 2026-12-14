# Building Pingol 01

Use a Windows developer shell with MSBuild (Visual Studio Build Tools with .NET desktop tools), a C# 7.1-capable compiler, .NET Framework 4.8 Developer Pack and the Windows .NET Framework compiler for the small test executables. The app is WinForms, Any CPU. The repository includes all fonts required for a clean build. No package restore or private font is required.

## Application and tests

From the repository root in PowerShell, run

```powershell
.\Build.ps1
```

The script verifies attribution, rebuilds Pingol.sln in Release mode and compiles isolated tests against bin\Release\Pingol.exe. The tests use loopback and temporary records under bin\QA. To repeat tests without rebuilding, run `.\Tests\Run.ps1`. The additional `-Integration` mode tests a second startup under the app mutex and an intentionally unresolvable .invalid hostname alongside loopback. DNS resolution policy can affect that test.

To rebuild manually, run `msbuild Pingol.sln /t:Rebuild /p:Configuration=Release`. The local release machine used the .NET Framework MSBuild engine with a Roslyn compiler adapter. Compiler and installer versions, file paths and timestamps can change binary hashes. Use the supplied SHA-256 manifest to identify this specific release.

## Installer

Install Inno Setup 6.7.3 or a compatible version. Put ISCC.exe on PATH or specify `-ISCC` with its full path.

```powershell
.\Build.ps1 -Setup
```

The installer definition is [Installer/Pingol.iss](Installer/Pingol.iss). The resulting file is dist\Pingol-01-Setup.exe. It checks for .NET Framework 4.8, installs to the current user's local Programs folder, offers desktop and sign-in choices, and creates a Start menu entry and registered uninstaller. The build script does not install or upload anything.

## Portable folder

Stage only these seven files in an empty Pingol-01 folder, then zip that folder.

- bin\Release\Pingol.exe and Pingol.exe.config at the top level
- LICENSE, NOTICE and THIRD-PARTY-NOTICES.md at the top level
- Fonts\Inter-OFL.txt and Fonts\Vazirmatn-OFL.txt under Licenses

Do not include the test executable, PDB files, records, credentials, personal fonts or an installer in that folder. Verify hashes of the extracted files against the staged files.

## Diagnostics

Use a separate desktop for live tray capture. `--tray-test` reads one input per line from standard input with separate test state. The title and tooltip identify the simulation. Close the input to exit. `--verify-loopback` and `--verify-live` take 21 actual samples, respectively against 127.0.0.1 and 8.8.8.8, and print timing records to redirected standard output. The live mode contacts a public address. The normal executable requires none of these switches.

The optional Tests/Profile.cs harness runs under the friend assembly name PingolTests.exe in a disposable copy of the build. Its arguments are destination count, open or hidden, both or tray, disk or memory, and duration in seconds. It records process CPU time, working set, GDI and USER counts, requests and replies. See [verification notes](docs/Verification.md) for the release checks.
