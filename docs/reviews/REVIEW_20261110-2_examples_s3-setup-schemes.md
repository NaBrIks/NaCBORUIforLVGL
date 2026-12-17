# S3 7-inch: Setup and Shared Color Schemes — 2026-11-10

[Русский](REVIEW_20261110-2_examples_s3-setup-schemes.ru.md)
> MCP results in this report refer to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


## Implementation

A 800×408 `Setup` page and a fourth bottom navigation button were added to the existing TPMS/GPS, Radar, and Trip project. The status bar and previous pages/bindings were preserved. Four choices: Light, Cream, Emerald, Dark; a label shows the current ID, and the selected button receives `CHECKED` via a normal binding. There is a simple live example.

Used the existing `examples/common/appearance` — the same module as Windows and LilyGO. Schemes are taken from the shared current Windows catalog and compiled by shared codecs into 8782 bytes of CBOR (`tools/appearance_image.mjs`). On S3, readonly `ui.scheme` and action `ui.select_scheme` are registered; the source is transmitted over the existing CBOR `/ws`. The UI references stable `global-static:ui.*`; switching schemes does not recreate the screen or implement a separate engine. For shared Appearance, the demo component is built with C++ exceptions. Core and API were not duplicated, NTP was not changed.

`examples/s3_style_lab/project/appearance-setup.mjs` is an example of transforming an authored project. It preserves geometry/events/bindings of earlier pages while replacing the testbench's hardcoded colors with shared roles. Custom graphics of user widgets may retain their own colors; complete recoloring of their internal rendering is not claimed by this work.

## Deployment and Verification

- S3 ESP-IDF 5.5.6/LVGL 9.6.0 build — PASS. App image 2053232 bytes, linker RAM 85020 bytes, Flash 2052829 bytes; this is not a full runtime memory estimate.
- Target identified via esptool and USB; real partition table and OTA metadata read. Only the app was written to the confirmed active `ota1`, hash verified. Bootloader, partition table, OTA metadata, NVS, and SPIFFS were not overwritten.
- Running saved project re-read via real MCP; `validate_document` passed against the board's capabilities. Saving used the current `revision` with an additional check before save, `persistent=true`.
- Setup and all four schemes verified with real MCP `clicked` events; `ui.scheme.id` confirmed `light`/`cream`/`emerald`/`dark`. The check waits for queue execution and snapshot publication, rather than treating the event ACK itself as the action result.
- All four bottom tabs traversed; Setup left open, final scheme Cream. `Binding errors` and `queueDropped` equal zero.
- After an explicit restart, the board served the saved project with Setup and the same revision again; the four selections and navigation passed again.

The page/modified project is saved persistently in the standard changes layer. The selected palette is currently stored only in runtime: after restart, Cream starts by default. This is explicitly not a new settings storage system. The MCP client addresses child page buttons via `instance` of its current `pageInstance` from `get_project_status`; identical local node IDs across different instances are not mixed up.

Verification is software-only, without a camera or manual touch. Physical image/backlight functionality is not claimed. Raw flashing logs, device addresses, MCP receipts, and measurements reside only in ignored `local/setup-s3-*`.
