<p align="center">
  <img src="Resources/Pingol.png" width="82" height="82" alt="Pingol">
</p>

<h1 align="center">Pingol</h1>

<p align="center"><strong>Know your connection.</strong><br>Real-time. Minimal. Private. Precise.</p>

<p align="center">
  <a href="https://github.com/MatinHariva/Pingol/releases/tag/v0.1.0"><img alt="Version 01" src="https://img.shields.io/badge/Version-01-800020"></a>
  <img alt="Windows 10 and later" src="https://img.shields.io/badge/Windows-10%2B-34343B">
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/License-MIT-34343B"></a>
  <a href="https://github.com/MatinHariva/Pingol/actions/workflows/ci.yml"><img alt="Windows verification" src="https://github.com/MatinHariva/Pingol/actions/workflows/ci.yml/badge.svg?branch=main"></a>
</p>

<p align="center">
  <a href="https://github.com/MatinHariva/Pingol/releases/download/v0.1.0/Pingol-01-Setup.exe"><strong>Download for Windows</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/MatinHariva/Pingol/releases/download/v0.1.0/Pingol-01-Portable.zip">Portable ZIP</a> &nbsp; · &nbsp;
  <a href="https://github.com/MatinHariva/Pingol/releases/download/v0.1.0/Pingol-01-SHA256.txt">SHA-256</a> &nbsp; · &nbsp;
  <a href="README.fa.md">فارسی</a>
</p>

Pingol is a lightweight Windows utility that shows the latest ping next to the clock. When a call breaks up or a game starts to lag, compare your router with an external destination, check for lost packets and see when replies returned.

![Pingol in dark mode with a latency graph, jitter, packet loss and the latest response](docs/screenshots/Overview-dark.png)

*Captured from Pingol 01 with simulated readings.* [Light mode](docs/screenshots/Overview-light.png) · [Persian interface](docs/screenshots/FA-Overview.png) · [Desktop widget](docs/screenshots/Widget.png)

## Get started

Use Windows 10 or later with .NET Framework 4.8. The desktop tests were run on Windows 10 at 100% scaling. Windows 11 and physical mixed-DPI displays remain unverified.

1. Choose the **installer** for a per-user installation, optional desktop shortcut and optional launch at sign-in. For **portable** use, extract the entire ZIP and run `Pingol.exe`. Both editions share your local preferences.
2. Open **Connections**. Pingol starts with one enabled target, Google DNS at `8.8.8.8`. Add your gateway or another host you can monitor.
3. Left-click the tray number to open Overview. Right-click for shortcuts, Focus mode or **Exit Pingol**. Closing the dashboard keeps monitoring active.

This release is unsigned. Windows SmartScreen may show a warning. Check the [release page](https://github.com/MatinHariva/Pingol/releases/tag/v0.1.0) and compare your download with the [published hashes](https://github.com/MatinHariva/Pingol/releases/download/v0.1.0/Pingol-01-SHA256.txt). Keep Windows security protections enabled.

## Read the tray at a glance

![Windows tray captures with sample inputs at native size and 5× magnification](docs/screenshots/Glass-detail.png)

| Default reading | What it means |
| --- | --- |
| 0–90 ms · green | Successful reply, including a valid zero |
| 91–230 ms · orange | Elevated round-trip time |
| 231–1000 ms · red | High latency, shown in full |
| 1000+ · red | Hover for the exact RTT above 1000 ms |
| OFF · gray | No valid reply from this target. The optional counter shows elapsed seconds. |

Set the thresholds in **Settings** and the colors in **Appearance**. Choose Glass, Dynamic Island, Transparent Numbers or Color Dot. Turn off Glass finish to restore Classic Color. A graph is also available. [Compare the styles](docs/screenshots/Styles.png).

## Find where the delay starts

| View | What you can do |
| --- | --- |
| [Connections](docs/screenshots/Connections.png) | Monitor multiple IPv4, IPv6 or hostname destinations and choose separate targets for the dashboard, tray and widget. |
| [History](docs/screenshots/History.png) | Review latency, packet loss and round-trip variation over a selected time range. Export measurements or [outage events](docs/screenshots/Outages.png) to CSV. |
| [Alerts](docs/screenshots/Alert-rules.png) | Set per-host thresholds, durations, recovery rules and cooldowns. Focus mode quiets notifications while probes continue. |
| [Widget](docs/screenshots/Widget.png) | Keep a compact readout on the desktop with optional graph, host and jitter. |
| [Appearance](docs/screenshots/Appearance.png) | Preview tray styles, change themes and adjust motion. Switch between English and right-to-left Persian in Settings → Preferences. |

Each view uses the latest completed ICMP reply for its selected destination. A failed echo can mean a host ignores ICMP. It does not establish a general Internet outage. Jitter here measures average absolute change between adjacent successful round trips. Missing samples break the sequence. [Measurement details](docs/Engineering.md) · [Latency comparison](docs/Latency.md) · [Performance tests](docs/Performance.md)

<details>
<summary>Watch the interface in motion · 8 seconds</summary>

![Screen recording of Pingol navigating its dashboard, settings and appearance with simulated readings](docs/screenshots/Motion.gif)

</details>

## Privacy and storage

No account, ads or telemetry. Pingol sends probes to enabled destinations. Hostnames use normal DNS resolution. Checking for updates contacts GitHub. Manual checks are the default, with an optional weekly check at startup. Updates require your action.

Preferences live in `%LOCALAPPDATA%\Pingol`. History starts in memory. Optional local retention ranges from 24 hours to 90 days. Uninstalling keeps the local profile. Review CSV files and screenshots for private destinations before sharing.

## Build and contribute

Open a Windows developer shell with MSBuild and the .NET Framework 4.8 Developer Pack and run `.\Build.ps1`. See [build instructions](BUILD.md) for the installer and tests, and [verification](docs/Verification.md) for coverage and limits.

[Report a bug or suggest a feature](https://github.com/MatinHariva/Pingol/issues/new/choose) · [Contributing](CONTRIBUTING.md) · [Private security reports](SECURITY.md) · [Changelog](CHANGELOG.md)

## Credits

**Pingol 01** was created on 13 December 2026 by **MatinHariva & mekabiz (Mahdi)**. A [MatinHariva project](https://github.com/MatinHariva/Pingol) designed with HARIVA OS.

Based on [PingoMeter by EFLFE](https://github.com/EFLFE/PingoMeter), Copyright (c) 2017 EFLFE. Distributed under the [MIT license](LICENSE). Inter and Vazirmatn are distributed under their [SIL Open Font Licenses](THIRD-PARTY-NOTICES.md). [Authors](AUTHORS.md) · [Contributors](CONTRIBUTORS.md) · [Notice](NOTICE) · [Brand guidance](BRAND-POLICY.md)
