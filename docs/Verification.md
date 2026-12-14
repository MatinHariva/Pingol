# Verification record · Pingol 01

**13 December 2026** · Windows 10 Pro 22H2, build 19045.6466 · .NET Framework 4.8 target · system scale 100%. The release binaries are unsigned.

| Artifact | SHA-256 |
| --- | --- |
| Pingol.exe | `64B0E5A5BF01DF3540C3A76AA925E8AED85E0244AB7021C73867CA0AFBE8AA96` |
| Pingol-01-Setup.exe | `47E0EB01A6C51EAC1C2C42ED0742C3BDA6C68D23ACE4D365345CB089798D875C` |

## Windows installation and real screen evidence

The clean Release output, launched QA process image, staged portable executable and installed copy all had the same executable hash. The Windows Desktop setup matched the compiler output. The intermediate installation and its shortcut were absent before the new setup ran. The final installer completed and Pingol ran from the per-user Programs directory. Start menu and desktop shortcuts, an uninstaller and the seven payload files were present. The SHA-256 of every installed payload file matched the portable folder. User preferences and the personal font survived the replacement.

An earlier install exercised the startup toggle on and off. No Pingol Run value was visible to the verification shell at the final check. That shell may have a separate registry view. A real Windows sign-out and sign-in was not performed. The final release's second --startup process detected the existing live instance and exited with code 0. The installed final copy was kept in place. Its own subsequent removal was not tested.

## Simulated readings in a real running process

The diagnostic input switch feeds Measurement objects into NotificationIcon.Publish, the same dispatch and drawing code as real samples. It bypasses the network and does not save test settings. The native screenshots came from Windows, including the actual Explorer notification area, with the displayed input controlled by the diagnostic runner.

- The native range run acknowledged every value from 0 through 1000. All **1,001** distinct captured tray fingerprints matched the expected sequence by pixel comparison. Samples used a 16 × 16 tray slot, comparing its inner 14 × 14 pixels with the corresponding release-rendered reference composited over this taskbar. The per-channel mean absolute error averaged 0.363 and peaked at 0.446 on a 0–255 scale. Acceptance was below 4. The captured fingerprints were also unique. This is a rendering and screen-placement test, not a human acuity study.
- Each separate tray strip is a native 680 × 40 crop. The indicator begins at x 267, y 12 in those strips. The labeled contact sheets copy its original pixels at 1× and use nearest-neighbor enlargement at 5× or 6×. The separate DPI-test sheet is a renderer exercise at seven sizes from 16 to 48 px. Only the 16 px slot was tested on a physical desktop.
- The first automatic range locator rejected the new bright-green zero because of its old color filter. The locator was corrected against the native 0 ms crop and the completed run used the same application binary.
- Boundary cases covered 0, 9, 10, 45, 48, 90, 91, 99, 100, 150, 230, 231, 250, 500, 750, 999, 1000, overflow, timeout, unreachable and recovery. The second sample series used boundaries 50 and 500, intentionally giving the first two ranges the same color. Tests also changed the numeral ink, restored defaults and compared the underlying neutral glass bitmap across all four statuses.
- Screen captures include eight pages in English and Persian, mirrored navigation, widget, menus, alerts, the outage timeline, English light mode and all four tray modes. The GIF contains 56 timed frames captured from the running app with simulated data. The dashboard content in these examples is illustrative. The loopback screenshots use actual ICMP.

![Four styles in Windows](screenshots/Styles.png)

## Live network and automated tests

[Latency measurements](Latency.md) detail the actual Internet comparison, including the earlier 99 limit, timing and the difference observed between independent clients. [Performance results](Performance.md) cover one, three and five destinations and the limits of these runs.

Tests/PingolTests.cs and Tests/GlassTests.cs passed against the release. They checked five simultaneous real loopback destinations, zero, independent destination failure against a reserved .invalid hostname, loss gaps, rolling variation, selected-host persistence, thresholds and colors, alert duration, cooldown, focus expiry, local record reopen, clear and CSV behavior. A synthetic interruption sequence produced two events and three seconds of observed downtime. Offline and timed-out inputs deliberately leave the RTT field blank in exports. A separate local test verified private IRYekan Bold. Tests without the private font used Vazirmatn and Inter.

Before publication, release URL and stable semantic-version parsing passed with controlled JSON. The latest-release endpoint had no public release available during development. Update checks never install binaries.

## Scope still open

No physical Windows 11 or mixed-DPI test, new sign-in, long-duration soak, or exhaustive localized error-dialog review. Actual notification delivery and audio playback depend on Windows settings and were not comprehensively tested. The bundled fonts are licensed separately. Screenshots may show a locally available font. The package uses Vazirmatn Bold for Persian on a clean profile.
