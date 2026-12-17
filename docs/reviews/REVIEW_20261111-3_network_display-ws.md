# WebSocket Preview Acceptance, 2026-11-11

[Русский](REVIEW_20261111-3_network_display-ws.ru.md)
S3 7″, 800×480 RGB565, DIRECT/2/Dirty, buffered RLE. On the same firmware and the same Setup page, standard HTTP auto-refresh was compared against waiting for the next revision over an already open WebSocket. Start of a second was estimated as the midpoint between two `system.clock/unixSeconds` reads via the S3 API. End was the first pixel change of the clock on the visible Windows Designer canvas. Single negative readings of −3 and −19 ms fall within polling uncertainty and do not mean the frame arrived before the second rolled over.

| Transport | Median | Max | Observed second transitions |
|---|---:|---:|---:|
| HTTP | 615 ms | 858 ms | 6 of 8 |
| WS | 133 ms | 200 ms | 8 of 8 |

This measures the behavior of the two update mechanisms, including HTTP polling wait. On `Radar` with a large animated area, a preliminary run did not yield enough pairs for a stable WS comparison. Positions of the two numbers and the scale on `Setup` matched across all measurements.

In a separate test, an in-flight transfer aborted after 13,707 bytes of the old scene. Over the same connection after `cancel`, 100,711 bytes of the new scene arrived. The maximum binary fragment in that run was 1024 bytes.

Verified Windows Designer, real S3 responses, and 389 tests of the shared JS codec. The image on the physical panel was not evaluated separately. After the measurement, `FULL/2/Dirty` with buffered RLE was restored and `Setup` was opened. The project was not modified.

## Full Frame After Fragment Size Increase

On the same Setup in `DIRECT/2/Dirty` with buffered RLE, a full frame weighed around 72 KB across all runs. The median of three full WS transfers dropped from 2.92 to 0.71 s. HTTP on the final firmware took 0.65 s. LVF2 and RLE are identical for both transports.

In the original implementation, one client network block was filled with 1 KiB, and the next one was sent after another LVGL pass. The new implementation packs up to 4092 bytes of LVF2 into the same 4 KiB block and keeps one prepared fragment while waiting. There is no full-frame copy.

In Designer, both full-size frames and switching of the `"Using HTTP"` and `"Using WS"` labels were verified. The window was left on HTTP. S3 was left in `DIRECT/2/Dirty` with buffered RLE. `DIRECT` was also set as the initial mode when no saved setting exists.
