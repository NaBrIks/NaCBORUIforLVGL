# NaWServer: Integration Update, S3, and Windows

[Русский](REVIEW_20261107_network_web-stack-s3.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


Date: 2026-11-07. Verified full example for Waveshare ESP32-S3-Touch-LCD-7 Rev1.2, ESP-IDF 5.5.6, LVGL 9.6.0, and sibling NaWServer `318732c`. Code of the sibling library was not modified. Addresses, USB identifiers, and raw hardware test logs remain in ignored `local/`.

## Build Changes

The first build revealed removal of `HandlerBase::canHandle` in the new NaWServer. `DataApi`, `ProjectApi`, and embedded assets were migrated to `routes() const` with exact stable `RouteDescriptor`s. Existing URLs and method handling, including OPTIONS/405, were preserved. HTTP/WS and request ownership remain in NaWServer; application queues and LVGL execution remain in the existing UI task.

Removed previous TCP/HTTPD backend selector settings. `build_s3.ps1` strips them from an existing `sdkconfig`, preserving WebSocket and HTTP stack size. ABI numbers, codecs, and the bindings engine were not changed. The `dependencies.lock` change affects only the manifest hash; managed dependency versions are unchanged.

Packing verification revealed that the browser production build contained notices, while the firmware packer picked up only index/assets. Now it also includes `licenses/*.txt` with MIME `text/plain`. Verified all **13 files** on the board: 643695 bytes of source assets, 217021 bytes gzip in Flash, including Vue/cborg/Tabler notices.

Final S3 build — PASS. Linker reports 84796 bytes of static RAM and 1985105 bytes of Flash; this is not an estimate of full runtime RAM. App image size: 1985504 bytes, SHA256 `438849e2802548f5b77a65f8213184237a754849a4a01de3a6366b5cbab501cf`.

## Deployment and Hardware Checks

Target board identified via USB serial and confirmed by esptool: ESP32-S3, 8 MiB PSRAM, 16 MiB Flash. Current partition table turned out to be OTA rather than the factory layout of the old example. Read partition table and boot log confirmed active `ota1`. Only the application was written to this existing slot; esptool verified the hash. Bootloader, partition table, NVS/PHY, OTA selection, and shared `project` SPIFFS were not written. Existing partition mounted successfully; saved project is accessible. The ordinary factory-only deploy helper was not run bypassing its check.

On the final image:

- 20 cycles of concurrent INFO/capabilities/data, single `boot_id`, no new binding errors; style, screen, and component WS received valid CBOR acknowledgements.
- All 13 HTTP assets matched the local production build byte-for-byte after decompression; original API URLs preserved.
- Existing composition check: local navigation, retain/cache reuse, release/recreate, cyclic load error, and return to full preview. These scenarios were also verified before the final addition of license assets.
- Real MCP stdio client fetched the board catalog. From empty documents, created a project with three pages and live binding on `demo.speed.kmh`; shared codec produced 1881 bytes of CBOR. Preview and diagnostic `clicked` switched the child page. Saved project revision did not change; saved entry was restored.
- Autonomous generator: over 4.2 s, received 24 coalesced `data_changed` frames for speed, sample sequence grows, values are fractional/smooth. After closing WS, the source kept publishing. Clock/network sources are also readable.
- Specifically read framebuffer observations from style ACK: two specified center RGB565 colors, red border, and increasing `frame_count`. Entry restored after check.
- In the final measurement: 76911 bytes internal heap free, 4728088 bytes PSRAM, HTTP task `stack_free` 5516 bytes. `bindingErrors`, `queueDropped`, and `rejectedEvents` — 0. A repeat read confirmed uptime growth with unchanged `boot_id`.

There is no camera or owner at the panel: physical image quality, backlight, and manual touch were not verified. Framebuffer/driver and software checks do not constitute visual acceptance of the physical panel.

## Windows as Primary Description Testbed

On existing real Windows LVGL, verified the same from-scratch project as JSON and CBOR, code generator via `publish_cbor`, actually rendered binding text, and nested navigation event. Hidden windows did not use mouse or keyboard; their snapshot was inspected.

Full Windows regression of 12 standard types, four schemes, writeback, popup, invalid loads, and JSON/CBOR — PASS. Resize of all four pages across five sizes — PASS. System check: 32 logical CPU, RAM, three GPU entries, 32-sample history off-page, missing/rejected values, and stable geometry — PASS.

Found an inaccuracy in the previous system test: with a third GPU, it required even invisible content of an explicitly scrollable list to fit in the page viewport. Only the test was fixed: it checks the immediate parent and scroll owner. Page root has no overflow. A strict check for mandatory GPU counter separately encountered an unavailable counter; it is not claimed that all three adapters provide valid load. Support for `unknown` was not converted into zero.

JS 311/311, MCP 8/8, `contract:check`, production build, and Uncrustify Check of 93 C/C++ files — PASS. Native runtime was not rewritten in this task; Windows EXE was reused to verify the shared engine, and no new Windows build is claimed.

## Next Direction

[Sectioned catalog, dynamic sources, and history](../ideas/IDEA_20261107_data_catalog-and-history.md) and [Android with voice designer](../plans/PLAN_20261107_designer_android-voice-designer.md) are recorded as proposals/plans. The new registry, history API, and Android have not been implemented yet. For further changes, the primary fast testbed is Windows with programmatic demo data; S3 verifies platform integration and resources.
