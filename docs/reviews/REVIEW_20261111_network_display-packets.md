# Preview Packets Hardware Acceptance, 2026-11-11

[Русский](REVIEW_20261111_network_display-packets.ru.md)
S3 serves `GET /api/view/frame?packets=1` via NaWServer. The same LVF1 stream is used for the initial screen, cyclic pass, and partial update. `since` is the latest completely accepted revision. A 204 response means there is nothing to update. Legacy clients can continue requesting regular BMP. Both forms read the same working display memory, without a separate snapshot.

Each packet has a 32-byte LE header: `LVF1` signature, pixel length, revision, screen identifier, `x/y/w/h`, canvas width/height, format, and flags. Code 1 denotes dense RGB565 LE rows; bit 0 marks the last packet of the response. Maximum pixels per packet is 4096 bytes. HTTP `Content-Length` reports the size of the entire update, `X-Frame-Crop-Height` reports its region height. The decoder validates bounds, sequence, and lengths before displaying a completed packet.

On the 7″ S3, FULL and DIRECT use the actual RGB controller buffers. During transfer, only the next bytes of a ready buffer are read. Wi-Fi delay does not hold a buffer away from the client. In single-buffer mode, reading is serialized with drawing. In two-buffer mode, LVGL draws into the other buffer and publishes the new pointer after LCD sync. DIRTY accumulates coordinates from flush into a bounded history. Pixel hashing is absent. Upon history loss, a full pass is needed. Cyclic mode and full pass use the same packets.

`GET /api/display/config` shows active and saved parameters. `POST /api/display/config` accepts CBOR `{mode:"full"|"direct",buffers:1|2,transfer:"dirty"|"cyclic"}`, saves them in NVS, and returns 202 before restarting. The built-in editor displays the settings on the `"Device"` page. Selection controls in physical Setup use the same persistence mechanism. Build flags `LVGL_CBOR_TRANSFER_DIRTY` and `LVGL_CBOR_TRANSFER_CYCLIC` select available modes; in this build both are enabled.

## S3, Same Dashboard with Moving Needle

First measurement of old BMP: 768066 bytes in 4.51–4.58 s. The new firmware with two buffers had roughly 750 KiB of additional free PSRAM relative to the warmed-up old firmware. Coordinate history is limited to 192 rectangles. The table shows free memory before load and first-run duration. CPU is `main` / `HTTP` task time relative to one core's time over the run window.

| LVGL | Buffers | Free RAM / PSRAM, KiB | CPU main / HTTP | First packet | Full response |
|---|---:|---:|---:|---:|---:|
| FULL | 2 | 70 / 4458 | 75.2% / 6.5% | 30 ms | 3.51 s |
| FULL | 1 | 70 / 5223 | 83.2% / 1.9% | 137 ms | 310272 bytes in 5 s, test stopped at limit |
| DIRECT | 1 | 70 / 5220 | 57.0% / 4.3% | 76 ms | 4.72 s |
| DIRECT | 2 | 70 / 4471 | 61.1% / 6.3% | 24 ms | 3.48 s |

In DIRECT/2 DIRTY, the next two responses for the 330×288 needle region took 0.90–0.93 s and 191616 bytes each. CYCLIC/DIRECT/2 returned 775680 bytes each in 3.45–3.51 s after the first frame. These numbers depend on Wi-Fi, current page, and render rate. In FULL/1, the owner observed flickering of the physical LCD. After returning to FULL/2, the owner confirmed normal display. Single-buffer modes are kept as laboratory options.

The page was switched when 10.2% of the first screen had been received. The response with the old identifier completed at 15.8%, accounting for bytes already queued/sent. The next response started from `(0,0)`, with the new identifier and full screen. No board restart occurred in this test.

## T-Display-S3 PARTIAL

ST7789 is connected over i80 and stores the frame in its own GRAM. LVGL uses two 20-line working strips; there is no full framebuffer on the MCU. The flush hook holds one packet up to 4128 bytes and 256 bytes of coverage mask. Data goes out over the existing USB adapter with the same LVF1 header. Passive mode on a static screen added 0 flushes. Lazy request finished drawing one missing strip at a time. From 29 packets, an actual 320×170 RGB565 frame of 108800 bytes was assembled on the receiving side. The build reports 25976 bytes of static RAM. An SPI device is not required for this test.

## Clients and Setup

The built-in editor was verified on S3 in a standalone Chromium. Two completed LVF1 responses were received. Both modes showed 3232 out of 775680 bytes at the first step. In atomic mode, the new canvas remained hidden until completion. In progressive mode, the canvas was visible during transfer. The project was not written during viewing.

Windows MAUI was tested separately on the real S3 stream. In both states of the checkbox, intermediate progress was present. In atomic mode, the count of intermediate writes to the visible canvas was 0; in progressive mode, greater than 0. The test instance was closed. A subsequent build with idempotent cancellation passed 388 JS tests and built with zero errors and warnings.

Physical Setup retained the `Night` button and previous schemes, gained an `Active/Draft` line and compact configuration buttons. Via ordinary LVGL pointer input, editing the draft and `Save and restart` were tested. After restart, `FULL, 2, RGB565, Dirty` are active. The project was read back and verified by CBOR. The first navigation tap right after startup happened before readiness and did not switch screens; a repeat tap after readiness successfully returned Setup.

Captures, bytes, and measurement results are saved in private `local/`.
