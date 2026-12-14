# Latency comparison · 13 December 2026

## Why the readings differed

The supplied PingoMeter 0.9.9 version kept the real RTT for the tooltip, then limited the numeric icon to 99 in NotificationIcon.DrawGraph. A larger graph range alone could not remove this display restriction. The earlier v3 and Pingol paths accept the full RTT. In the two comparative runs the instrumented original drew 99 in all 42 cases because every reply was greater than 99 ms.

Source comparison found that all three implementations used ICMP, four bytes, a 5000 ms timeout, 8.8.8.8 by default and PingReply.RoundtripTime. The original started with a 999 ms wait and slept 3000 ms by default **after** each reply. V3 and Pingol default to a 500 ms start cadence. Different cadences place packets at different points in network load. Independent replies can vary considerably, even at a matched cadence.

## Method

The comparison used two groups of 21 actual IPv4 probes per program, on one Windows 10 machine. The common target was 8.8.8.8, payload four bytes, timeout 5000 ms, nominal start interval one second. The programs ran concurrently and sent separate packets. No overlapping send was forced when a reply took longer than the interval.

- Original PingoMeter source at 269577089ac702a420c73a58990f08b765f6265e was rebuilt for measurement with logging, matched start scheduling and a 21-sample stop. The original RTT and numeric-clamp logic was retained.
- The v3 comparison build used its normal ICMP and rendering paths with the matched interval, logging and a 21-sample stop.
- Pingol ran the final release executable with the explicit --verify-live diagnostic switch. The dashboard and widget were visible to the app. Each row recorded the raw reply, timing, tray value, dashboard, widget and native tooltip.
- Windows ping.exe used `-4 -n 21 -l 4 -w 5000 8.8.8.8`. Its log records when an output line arrived. Only its RTT field is used for comparison. No dashboard or widget timing applies to the older programs or Windows ping.

## Real Internet replies

All 168 probes returned replies. Values are in milliseconds. Means use individual RTTs, so they retain fractions lost by the Windows summary.

| Client | Run 1 min–max | Run 1 median | Run 1 mean | Run 2 min–max | Run 2 median | Run 2 mean |
| --- | --- | ---: | ---: | --- | ---: | ---: |
| Original | 156–579 | 178 | 281.05 | 153–2000 | 200 | 581.00 |
| Mekabiz v3 | 155–893 | 188 | 303.81 | 159–1894 | 230 | 572.10 |
| Pingol 01 | 164–1012 | 191 | 287.67 | 159–1894 | 230 | 573.29 |
| Windows ping | 151–893 | 209 | 310.81 | 151–1894 | 316 | 613.62 |

V3’s mean relative to the original changed from +22.76 ms to −8.90 ms. Pingol’s changed from +6.62 ms to −7.71 ms. These trials reproduced a difference close to 20 ms in one comparison and a difference in the other direction in the next. They do not establish a fixed arithmetic offset or a unique network cause. No correction factor was applied.

**42 of 42 Pingol dashboard, widget and tooltip values matched the corresponding successful RTT exactly.** The 37 in-range replies also matched the numeric tray directly. The other five used 1000+ on the tray with the complete RTT retained in all detailed views. Separate live loopback measurements returned 0 ms on all 21 probes and displayed zero. A 1001 ms simulated case exercised the exact transition just over the limit.

## Time after measurement

| Destination view | Median | 95th percentile | Maximum |
| --- | ---: | ---: | ---: |
| Tray assignment or reuse | 1.631 ms | 4.749 ms | 12.933 ms |
| Dashboard update | 7.731 ms | 15.302 ms | 18.562 ms |
| Widget update | 8.320 ms | 16.258 ms | 20.733 ms |

These 42 durations start at completion of the network request. They measure application dispatch and update completion. Physical screen refresh and Explorer composition were outside the timer. None of these durations is added to the RTT. The 95th percentile uses nearest rank. Raw logs and taskbar captures containing unrelated desktop information are excluded from public downloads.
