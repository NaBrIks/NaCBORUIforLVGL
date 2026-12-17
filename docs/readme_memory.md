# Memory, firmware size, and response

[Русский](readme_memory.ru.md)

Measurements taken on 2026-11-12 for NaCBORUIforLVGL based on `9b083a5` with the fixed build of the profile without `ProjectService`. The main matrix covers the Waveshare ESP32-S3 Touch LCD 7 (800 × 480), ESP-IDF 5.5.6, LVGL 9.6.0, PlatformIO, Release. `NaWServer` and the remaining dependencies are identical across all rows of the matrix. The ESP-IDF configuration and LVGL memory allocator mode are also identical.

## Feature cost in the S3 build

| Profile | App binary, B | Binary Δ, B | ELF Flash, B | Static RAM, B | RAM Δ, B |
| --- | ---: | ---: | ---: | ---: | ---: |
| Full | 2,092,960 | — | 2,092,557 | 94,156 | — |
| Without embedded editor | 1,856,192 | −236,768 | 1,855,785 | 93,996 | −160 |
| Without project HTTP API | 2,073,552 | −19,408 | 2,073,153 | 93,996 | −160 |
| Without ProjectService | 2,010,704 | −82,256 | 2,010,301 | 93,748 | −408 |

Disabling the editor removes packed web assets from the application binary. A standalone editor can still talk to the remaining APIs. Disabling only the project HTTP API leaves `ProjectService` itself and storage in the firmware. The final row excludes the service, project stores, and project HTTP API from the build. The CBOR packet decoder remains needed for built-in schemes.

Rebuilding the Full profile yielded 2,090,976 B. The variance was 1,984 B (1.9 KiB), with identical static RAM and `.flash.rodata` section. Deltas in the table are calculated relative to the first build.

| ELF section, B | Full | Without editor | Without project API | Without ProjectService |
| --- | ---: | ---: | ---: | ---: |
| Code `.flash.text` | 1,416,986 | 1,414,598 | 1,399,294 | 1,344,730 |
| Constants `.flash.rodata` | 545,288 | 310,904 | 543,576 | 535,288 |
| Initialized data `.dram0.data` | 22,476 | 22,476 | 22,476 | 22,476 |
| BSS `.dram0.bss` | 71,680 | 71,520 | 71,520 | 71,272 |

![Application Flash size and static RAM across profiles](images/readme-s3-memory.png)

`firmware.bin` is the application binary size. Separate bootloader, partition table, and SPIFFS images are excluded from this figure. Flash and RAM in the PlatformIO report are summed from ELF sections. Static RAM covers initialized data and BSS as counted by PlatformIO. Task stacks, heap, network buffers, and framebuffers are measured separately.

On this board one application slot is 5 MiB, and total Flash is 16 MiB. The SPIFFS image occupies a separate 4 MiB partition. That is the partition size, not the sum of screen and style bytes.

### How to reproduce

1. In a single checkout, build the web editor (`npm ci`, `npm run build`), pack it (`node tools/pack_assets.mjs`), and build the baseline profile (`./tools/build_s3.ps1`).
2. Select one at a time: `-WithoutEditor`, `-WithoutProjectApi`, `-WithoutProject`. Before each comparison, verify that the ignored `sdkconfig.<profile>` matches `sdkconfig.s3`. For a clean comparison, use the exact same `sdkconfig` and flags `LVGL_CBOR_EMBED_EDITOR=OFF`, `LVGL_CBOR_PROJECT_API=OFF`, and `LVGL_CBOR_PROJECT_SERVICE=OFF` respectively. To disable the service, also disable its HTTP API. The CBOR packet decoder remains available to the demo for built-in color schemes.
3. Build profiles sequentially. ESP-IDF Component Manager in a shared directory may update `managed_components` when configuring another profile. Verify resulting `sdkconfig` values, RAM/Flash summary lines, and `.pio/build/<profile>/firmware.bin` size.
4. For dynamic measurements, compare the same page, client count, transport mode, and time window. Capture `/api/info` and `/api/display/config`. An identical `boot_id` ties a sample to a single board boot.

Example of incomparable builds: an older profile enabled LVGL's built-in allocator with a 64 KiB pool while the baseline used libc. That difference shifts BSS and memory placement. Those measurements are excluded from the matrix.

## Working RAM and display PSRAM

Waveshare uses full-size RGB565 panel buffers in PSRAM in both DIRECT and FULL modes. One buffer is `800 × 480 × 2 = 768,000 B` (750 KiB); two buffers are 1,536,000 B (1500 KiB). Switching from two buffers to one reduces **raw framebuffer memory by 750 KiB**. Extra reserves and driver alignment are not included here. DIRECT shrinks the redraw and transfer region while keeping each buffer's size unchanged.

Adaptive RLE allocates a 4096 B working buffer for one chunk when allocation succeeds. Streaming RLE and RAW operate without that temporary buffer. Shared TCP/WS memory and panel working buffers remain separate. [Frame protocol and transport modes](readme_display_feedback.md)

### Measurement on a running 7″ board

Active configuration: DIRECT, two buffers, RGB565, Dirty, buffered RLE. Across 9.36 s, 12 reads of `/api/info` were performed. Settings and firmware did not change during the observation window.

| Metric | Result |
| --- | ---: |
| Free internal 8-bit RAM | 66,295–66,415 B |
| Free PSRAM | 4,490,648–4,501,912 B |
| HTTP `/api/info`, min / median / max | 38.7 / 84.2 / 134.0 ms |
| Average dual-core CPU load by Idle time | 43.0% |
| `main` and `naw_tcp_http` task time over window | 73.9% / 5.6% of one core |

This observation reflects the active configuration, including the API polling itself. Task time is calculated from FreeRTOS counter deltas. Dual-core load is the fraction of time outside `IDLE0` and `IDLE1` relative to total dual-core time. This is neither a load comparison across profiles nor frame delivery latency. No other profiles were flashed during this run. Dynamic memory of disabled features cannot be inferred from static RAM.

## How frame transfer changes

Separate hardware trials on 2026-11-11 compared variants on the same board and page. On Dashboard in DIRECT/2/Dirty, adaptive RLE shrank updates from 187.1 to 20.9 KiB and from 1.09 to 0.39 s. HTTP task time rose from 4.65 to 6.23% of one core during the update window. In another test, a second-tick update in Designer under the same display mode appeared with a median of 615 ms over HTTP and 133 ms over WS. That is time until visible change including polling interval, not network RTT.

In an earlier frame test, DIRECT/1 left 5220 KiB of free PSRAM, while DIRECT/2 left 4471 KiB. The 749 KiB difference is close to the theoretical 750 KiB. Visual behavior of single-buffer modes is documented in the chunking report.

[RAW and RLE](reviews/REVIEW_20261111-2_network_display-rle.md) ·
[HTTP and WS](reviews/REVIEW_20261111-3_network_display-ws.md) ·
[Single and double buffering](reviews/REVIEW_20261111_network_display-packets.md)

## Compact LilyGO display

T-Display-S3 (320 × 170, RGB565, PARTIAL) allocates two 20-line DMA buffers in internal RAM. Payload size is `320 × 20 × 2 × 2 = 25,600 B` (25 KiB). No full-frame buffer exists on this path.

| Built LilyGO profile | App binary | PlatformIO static RAM |
| --- | ---: | ---: |
| USB | 1,021,616 B | 26,120 B |
| USB + Wi-Fi/WS | 1,674,320 B | 48,892 B |

This compares two complete profiles. The difference includes Wi-Fi and `NaWServer` along with WS support, not the size of the WebSocket module alone. [LilyGO build and limits](../examples/lilygo_t_display_s3/README.md)
