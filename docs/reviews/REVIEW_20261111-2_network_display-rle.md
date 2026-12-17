# LVF2 and RLE Acceptance, 2026-11-11

[Русский](REVIEW_20261111-2_network_display-rle.ru.md)
Waveshare 7″ S3, RGB565, 800×480, two buffers, Dirty transfer mode. Measurements were taken via NaWServer on the TPMS/GPS page. Sizes below include LVF2 headers and exclude HTTP/TCP. Duration is from request to end of HTTP stream. CPU is the fraction of one core's time from FreeRTOS counters of the HTTP task. For updates, this is a window of three requests with two 400 ms pauses. Three measurements are summarized by median duration. Firmware was flashed to the active app OTA slot.

| LVGL | Encoding | First frame, KiB / s / CPU HTTP | Update, KiB / s / CPU HTTP |
|---|---|---:|---:|
| FULL | RAW | 757.5 / 3.87 / 6.47% | 757.5 / 3.89 / 5.60% |
| FULL | RLE, buffer | 90.5 / 0.75 / 18.75% | 90.6 / 0.70 / 14.45% |
| FULL | RLE, stream | 90.4 / 0.68 / 19.88% | 90.6 / 0.71 / 14.00% |
| DIRECT | RAW | 757.5 / 3.79 / 5.93% | 187.1 / 1.09 / 4.65% |
| DIRECT | RLE, buffer | 90.5 / 0.78 / 18.22% | 20.9 / 0.39 / 6.23% |
| DIRECT | RLE, stream | 90.5 / 0.75 / 17.72% | 20.7 / 0.37 / 6.21% |

The LVGL task during the first-frame window occupied 73.7–74.6% of one core in FULL and 59.2–61.9% in DIRECT. Free internal memory was about 69 KiB. Turning off the packet buffer removes a 4096-byte allocation. When that allocation is unavailable, the firmware logs the failure and falls back to streaming RLE. There is no whole-frame buffer in the transport.

In the main matrix, the clock had not yet synced after restart. A separate DIRECT measurement after sync transmitted the clock `(7,0, 138×28)` and the needle `(454,76, 330×288)` as two zones, 50 packets, 22,318 bytes in 0.412 s. Designer rendered those same two zones in progressive mode and accepted the update with Progressive disabled. Clicking from Designer opened the TPMS/GPS page. After the test, the board returned to `FULL/2/Dirty` with buffered RLE and the Setup page. The saved project revision matched the initial one.

Tests: 389 JS tests, two NaWServer TCP tests over slow transport (exact length and EOF), S3 and Designer Windows builds, and a real Designer frame check. The protocol was verified on the board and in Designer. Physical display image quality was not evaluated separately.
