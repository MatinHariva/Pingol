# Release notes

## Pingol 01 · v0.1.0 · 13 December 2026

Created by MatinHariva & mekabiz (Mahdi). Based on PingoMeter by EFLFE, 2017, through the Mekabiz v3 edition.

- Replaced the old two-digit cap with vector numerals for 0–1000 and a raised plus for overflow. The default translucent tray tile has a fixed smoked-glass surface, rounded edge and diagonal reflection. Only the foreground changes with latency. Classic Color remains available with the glass switch off.
- Retained dynamic, transparent and graph options. Added Color Dot, custom thresholds, contrast, preview, offline seconds and a desktop widget with independent destination selection.
- Unified the latest completed ICMP result, including zero, across views. Kept the four-byte packet, 5000 ms timeout and configurable interval. Improved shutdown with slow replies in flight.
- Added multiple destinations, per-host statistics, rolling RTT variation, session or local history, CSV, outage sessions, configurable alerts, Focus mode and a detailed hover card.
- Added eight bilingual pages with mirrored Persian navigation, embedded Inter and Vazirmatn, private font loading, light and dark styling, reduced motion and a compact upstream credit in About.
- Added opt-in update checks through GitHub Releases, single-instance activation, per-user installation, optional sign-in launch and desktop shortcut. No background updater.
- Preserved the MIT text and bundled OFL notices. Added a Windows build check, bilingual guides and verification notes. The binaries are unsigned.

### Known limits

Windows allocates the tray slot. Four digits and overflow occupy very few physical pixels at 100%. The verification machine ran Windows 10. Windows 11, physical mixed-DPI displays, a new sign-in and long-duration endurance still need separate checks. See [verification](docs/Verification.md).
