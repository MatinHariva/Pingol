# Performance and stability

Windows 10 Pro 22H2, build 19045.6466, 100% system scale. The table uses the release assembly under Tests/Profile.cs with real loopback replies at a nominal 500 ms interval. Each configuration used a separate profile. Numbers include the application and profiling harness in the same process. Dashboard and widget were either both closed or both present as shown.

| Targets | Visible UI | History | Duration | CPU | Working set MiB | GDI | USER | Replies/attempts |
| ---: | --- | --- | ---: | ---: | --- | --- | --- | ---: |
| 1 | Tray only | Memory | 18 s | 0.17% | 39.3 → 39.6 | 15 → 15 | 16 → 14 | 44/44 |
| 1 | Open + widget | Memory | 18 s | 0.61% | 52.8 → 54.6 | 76 → 76 | 48 → 45 | 44/44 |
| 3 | Open + widget | Memory | 18 s | 1.04% | 59.0 → 61.0 | 106 → 106 | 85 → 82 | 132/132 |
| 5 | Open + widget | Disk | 24 s | 1.24% | 60.1 → 63.4 | 106 → 106 | 87 → 85 | 280/280 |
| 5 | Tray only | Disk | 20 s | 0.08% | 41.0 → 42.0 | 15 → 15 | 22 → 21 | 240/240 |
| 1 | Tray only | Memory | 180 s | 0.15% | 39.1 → 40.0 | 15 → 15 | 16 → 15 | 368/368 |
| 5 | Tray only | Disk | 360 s | 0.30% | 40.9 → 47.8 | 15 → 15 | 22 → 23 | 3640/3640 |

CPU equals process CPU time divided by measured elapsed time, expressed as a percentage of one logical processor. Short measurements are sensitive to CPU accounting resolution. Working set is the resident process footprint, shown at the start and end. Counters include the four-second warm-up. CPU and elapsed time exclude warm-up. No disk error was flagged.

## Comparison

| Test | CPU time / elapsed | Working set MiB | Interpretation |
| --- | --- | --- | --- |
| Earlier v3, tray only, 16 loopback intervals | 15.625 / 7996 ms | 28.8 → 28.8 | 0.20% of one processor. Earlier short run. |
| Pingol 01, tray only, 1 target | 265.63 / 179995 ms | 39.1 → 40.0 | 0.15%. Larger working set with bounded history and the expanded app. |
| Early Pingol baseline, dashboard and widget, 16 intervals | 343.75 / 15988 ms | 35.1 → 37.8 | Live loopback with verification logging. |
| Final Pingol, dashboard and widget, 16 intervals | 296.875 / 16001 ms | 44.4 → 47.1 | Same verification method, 1000 ms interval. |
| Early Pingol, 160 rapid changes | 1468.75 / 10163 ms | 33.9 → 38.9 | Synthetic inputs with both views. |
| Final Pingol, 160 rapid changes | 1312.5 / 10140 ms | 41.7 → 46.6 | GDI 40 → 40, USER 47 → 48. |

The full app costs roughly 11 MiB more resident memory in the tray-only comparison. Bilingual fonts load into private font collections, history grows up to a fixed per-host limit, and open views allocate additional controls and drawing buffers. The tests did not isolate the memory attributable to each component. The earlier v3 run is shorter, with fewer features, so the small difference in CPU should not be read as a speed ranking.

## Stability checks

- The six-minute five-host profile ended with 3,640 replies, a 6.8 MiB working-set increase, stable GDI count and one more USER object. This checks short-term operation while accumulating samples. It cannot establish an overnight plateau.
- The release renderer processed 10,000 hidden changes after warm-up in 1260 ms. GDI stayed at 15, USER stayed at 11 and the managed heap after collection changed from 362,680 to 362,848 bytes. This isolates rendering without a visible Explorer update.
- In the interactive run the exact executable handled 160 rapid changes, the full-range tray sweep and independent boundary samples. The separate process-exit check completed 15 of 15 simulated sequences with exit code zero.
- An earlier experimental build exited once with 0xC0000374 during a high-latency diagnostic run. Scheduling and shutdown were changed to use bounded background Ping.Send calls and drain active work before disposing resources. The two final Internet comparisons, including replies over one second, exited normally. This is a regression check. It cannot prove the original crash cause or rule out every future failure.

The profiling harness is in [Tests/Profile.cs](../Tests/Profile.cs). Diagnostic inputs, repeated readouts, active windows and system load affect these measurements.
