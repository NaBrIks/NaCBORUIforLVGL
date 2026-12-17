# S3: New TCP HTTP/WS Stack and Full Image

[Русский](REVIEW_20261028_network_tcp-hardware.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

Date: 2026-10-28. Tested on real Waveshare ESP32-S3-Touch-LCD-7 Rev1.2,
LVGL 9.6.0, ESP-IDF 5.5.6, Espressif32 8.0.0. The sibling working copy of NaWServer
contained local modifications on top of `632dafd`; they were not modified by this project.
The result applies to that tested working copy, not to the unmodified remote commit.
Original logs, identifiers, addresses, and snapshots remain in ignored `local/`.

## Change and Detected Failure

The application uses `HttpServer + TcpHttpBackend + IdfTransport` instead of the previous
`Server/native HTTPD` wrapper. HTTP/WS routes, JSON/CBOR codecs, ABI, and the UI
queue are preserved. Static gzip assets are sent via `sendImmutable`;
dynamic snapshots use regular `send`.

On the first image with an HTTP worker stack of 6,144 B, repeated `INFO/capabilities`
requests triggered reset reason 5 (interrupt watchdog), with stack headroom around 868 B.
A readable panic backtrace could not be obtained over the available UART link;
the exact stop location was not established from a trace.

After increasing the application HTTP worker stack to 12,288 B, the same tests pass.
High-water reserve after load is 5,828 B: measured usage around 6,460 B
exceeds the previous 6,144 B. Watchdog was not disabled and its timeout was not increased.
This justifies the application's profile, not a universal NaWServer minimum.

## Flashing

Per explicit instruction from the owner, the previous project was not archived. After verifying
chip/MAC, bootloader (`0x0`), partition table (`0x8000`),
application (`0x10000`), and 4 MiB SPIFFS (`0xC00000`) were written and verified by hash. NVS/PHY were not erased.

Application: 1,945,744 B, SHA256
`ec120df3862b49c49440e41511d3fa799ce9dd102a71e88e4e07362c07507ee0`.
Linker: static RAM 84,436 B, Flash 1,945,345 B. These are build sizes, not free RAM.
For diagnostics, a local ignored `sdkconfig` with UART0 console was used;
regular defaults preserve the project's configured USB console.

The initial project has four pages: `dashboard`, `radar`, `trip`, and `shell`.
Entry is `shell`, with a statusbar, container, and three bottom buttons.
Child pages retain their design sizes: `dashboard` content is taller than
the container area and scrolls. Full flashing provisions the project SPIFFS;
subsequent diagnostic checks did not save the project.

## Verification

| Check | Result |
|---|---|
| JS / MCP unit / contract:check / production frontend | 298 / 8 / PASS / PASS |
| Full and incremental S3 build | PASS; ELF contains TCP backend, native HTTPD backend absent |
| Generated sdkconfig migration and restart | PASS; TCP/WS/12 KiB, unrelated setting preserved |
| 20 rounds of parallel INFO, capabilities, data | PASS; stable boot_id |
| CBOR ACK: /ws, /screen-ws, /component-ws | PASS |
| Real stdio MCP → device | 32 screen swaps and style application: PASS |
| Nested navigation | PASS; retain/cache reused, release recreated |
| Cyclic nesting | PASS; selected tab preserved, child instance absent, error placeholder diagnosed |
| Full preview | PASS; resets instances, does not write saved project |
| Data and events | `bindingErrors=0`, `queueDropped=0`, `rejectedEvents=0`, `lastError` empty |
| Statusbar sources | `network` `known`; `clock` `synchronized`, seconds incrementing |
| Final full image | HTTP/all WS/nested pages re-PASS; `boot_id` unchanged |
| Embedded editor in Chrome from real MCU | HTTP/WS online; loading four pages, shell tree, `system.clock/localTime` schema, preview and return home: PASS |
| Browser console | no errors or warnings |
| USB camera | LCD shows project, time sync status, and IP; exposure/focus restored |

Limitations: navigation events were injected via the diagnostic API,
physical touch presses were not tested. The bottom of the LCD is out of camera frame;
the menu is confirmed by project data, runtime transitions, and browser preview.
CSS preview does not execute LVGL and shows placeholders for native components
and static text before runtime bindings apply on the MCU.
NTP and Bluetooth sources were not modified in this task.
