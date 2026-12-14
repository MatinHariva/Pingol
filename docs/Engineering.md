# How Pingol measures and displays latency

## One measurement stream

The application is a Windows Forms process using a session-local mutex and an activation event. A normal second launch signals the existing dashboard. A second sign-in launch exits quietly. Diagnostic instances are separate. The per-user Run entry points at the installed path with --startup. Its removal checks the command so an unrelated registration is left alone.

Monitoring.cs maintains one service with up to 24 configured destinations. The default is one enabled target. IPv4, IPv6 and resolvable hostnames are supported. The gateway preset looks up an active interface. Primary, tray and widget selections use stable destination IDs. Each target has its own recent samples, counters and alert state.

Each enabled host has a cancellable scheduling loop. A shared capacity of four and a per-host slot limit the number of outstanding requests. The synchronous System.Net.NetworkInformation.Ping.Send call runs on a worker, with four zero bytes and a 5000 ms ICMP timeout. Hostname resolution adds work outside the measured RTT. A slow reply consumes its interval. The scheduler skips overdue waits without initiating overlapping requests to the same target. Editing or pausing a target cancels its old session. Shutdown allows an issued echo to finish, with a bounded wait.

The service publishes PingReply.RoundtripTime on success and a distinct failure state otherwise. NotificationIcon.Publish passes the value to the selected tray, tooltip, dashboard, widget and history. Stopwatch measures schedules and diagnostics only. A successful zero is valid. Negative sentinel values never enter the latency average. Primary, tray and widget can intentionally show different targets.

## Rendering

In the upstream project NotificationIcon.DrawGraph clamped the numeric value to 99 after the tooltip had received the full number. The new tray uses a separate renderer and preserves the original sample. The graph height limit affects graph geometry only. The optional offline counter caps elapsed seconds separately.

The default style precomputes a single translucent, status-independent glass bitmap at the system small-icon size. It uses distance to the rounded border, two edge highlights and a restrained diagonal reflection. The interior retains alpha at full intensity. A vector glyph receives a fine dark keyline followed by the status ink. The Latin tabular cells use precomputed Segoe UI outlines and a dedicated four-digit path that keeps each zero open. Above 1000 a raised plus occupies a separate strip. This is alpha compositing inside an ordinary NotifyIcon. It does not sample the desktop or modify Explorer.

| Reading | Earlier v3 nominal height at 16 px | Pingol glass | Change |
| --- | ---: | ---: | ---: |
| 1 digit | 12 | 14 | +16.7% |
| 2 digits | 11 | 13 | +18.2% |
| 3 digits | 9.5 | 12.1 | +27.4% |
| 1000 | 9 | 12.4 | +37.8% |

These are vector design heights before rasterization. The measured Windows tray slot remained 16 × 16 px. At other system scales the app creates a native-sized bitmap. Physical mixed-DPI movement has not been tested. There is no uniform 40% enlargement. A live reading changes immediately, without interpolation. Repeating a numeric value can reuse its last icon. Replacing an icon disposes the old wrapper and releases its native handle. The glass cache, pens and glyphs are disposed on a theme change or shutdown.

![Windows tray comparison](screenshots/Tray-comparison.png)

## Statistics and history

- Packet loss is failed attempts divided by all attempts. Availability in a history range is replies divided by attempts with known status. Unknown results are excluded from that denominator. These are sample ratios and can differ from wall-clock availability.
- Rolling RTT variation is the arithmetic mean of the absolute differences between adjacent successful RTTs inside the selected window (default 20 probes, configurable 2–120). A failed sample breaks adjacency. With no valid pair, the display is a dash. Session or historical averages use their own valid pairs. This measures round-trip variation. It cannot determine one-way network jitter.
- A destination outage requires at least two consecutive known failures. The period runs from first failure to the next success, or to the last observed failure when the end is unconfirmed. Unknown status, session boundaries and long gaps break continuity. A slow success is still a reply. The interval between probes limits timing precision.
- The live ring holds 1,201 samples per destination. Session history keeps up to 36,000 per destination in memory. Optional persistence groups data by host ID and UTC day. Each 13-byte record stores UTC ticks, signed milliseconds and a status byte with an observation-break bit. Buffered batches are flushed on a four-second timer and on normal disposal. A crash can lose the latest batch.
- Disk choices cover 24 hours, 7, 30 and 90 days. Cleanup is by UTC day, so the oldest partial day can remain until pruning. Decreasing retention can remove existing files. History deletion is local. CSV contains explicit UTC timestamps, empty RTT for missing replies, per-pair RTT change and cumulative loss. Outage exports identify an unconfirmed end separately. Names and addresses in exports can be sensitive.

## Rules and presentation

A per-host rule can watch sustained high latency, consecutive failures, recovery, rolling packet loss and RTT variation. It evaluates on completed samples. Cooldowns are per event, with a 90% reset boundary for active high-value conditions. The alert list is session-local and holds 120 entries. Optional custom audio validates a local PCM WAV under the size limit. Focus can last 30, 60 or 120 minutes, or until manually ended. It suppresses sound and banners while monitoring and logging continue.

The native tooltip contains the latest result and address within the shell limit. The optional hover card reads current state, summary metrics and freshness. Widget and menu use the same event stream. Motion.cs limits animations to interactions and honors the Windows client-area animation and high-contrast settings. English uses embedded Inter. Persian uses a private authorized font when present or embedded Vazirmatn Bold. The local font lookup supports YekanBakh-Bold.ttf and IRYekanBold.ttf. Technical identifiers and tray digits preserve their reading order.

Settings are stored under the local application data Pingol directory. The optional weekly update check is considered at startup after seven days. The manual check uses the canonical GitHub latest-release endpoint, validates stable version and exact project tag URL, and uses a timeout and rate-limit backoff. It displays release text and opens the official release on request. No binary is installed or executed by this checker.
