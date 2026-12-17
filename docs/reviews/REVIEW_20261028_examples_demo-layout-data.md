# Layout Acceptance and CBOR Demo Speed

[Русский](REVIEW_20261028_examples_demo-layout-data.ru.md)

Date: 2026-10-28. Changes apply to the S3 example, shared browser data ingestion,
and read-only binding projection. Core and screen/style protocols were not changed.

## Verified PC Checks

- 301 JS tests, including runtime snapshots, bootstrap/WS races, disconnect/reset,
  and no mutation of the authoring model; production build, contract:check — PASS.
- 8 MCP tests — PASS.
- Real LVGL 9.6.0/MSVC loaded the shipped project with global styles,
  the shell, and all three pages. Container area 800×408; verified coordinates
  of all visible descendants, including internal native objects, no overlap
  between adjacent components, and zero container overflow.
- LVGL raster frames inspected for dashboard/radar/trip. Needle, scale,
  digital readout, units, radar labels, and indicators are completely visible.
- In real ScreenRuntime/DataRegistry, verified application of fractional values
  43.125 and 179.625 through binding to the native speedometer without needle rounding.
- Speed model: bounds, 25 Hz continuity, extrema, and skipping delayed samples — PASS.
- Shared CBOR adapter: committed snapshots only, initial unknown state,
  change coalescing, retry on backpressure, stale, size, and teardown — PASS.
- ESP-IDF 5.5.6 / S3 build — PASS; static RAM 84,492 B, Flash 1,958,741 B.

## Hardware and Browser Verification

Application and project SPIFFS were written to the identified S3, both regions
verified by hash; partition table, bootloader, and NVS preserved. App size
1,959,152 B, SHA256 `ce7860a2a20ed4755d99f4ef8476a787995bd770d895a382f7f284fa76cdfbcc`.

- Saved entry is `shell`; pages dashboard/radar/trip are 800×408.
- Real `/ws`: over 4.2 s, received 24 speed events with fractional values;
  sequence increments monotonically, bounds and deltas match the model.
  After closing the client, the counter continues incrementing.
- HTTP and ACKs of all three WS endpoints, followed by four groups of nested navigation checks,
  cache/retain/release, and loop placeholders — PASS. Boot is stable; `bindingErrors`,
  `queueDropped`, and `rejectedEvents` are zero, `lastError` is empty.
- Embedded editor loaded the saved project. Across all three pages,
  browser content has `clientWidth/scrollWidth=800`, `clientHeight/scrollHeight=408`.
  Time, IP, and current `reading_number` argument update from CBOR events.
- With auto-apply enabled, incoming values do not switch the MCU into preview
  and do not change the saved project revision. The setting was restored after testing.
- Browser console: no errors/warnings; the editor tab URL stayed the same.
  Spontaneous navigation to another site did not reproduce.
- Two USB camera frames show different needle positions and readings 1 and 3,
  sync status, and IP. Camera exposure/focus restored. Part of the LCD is out of
  frame; full geometry is confirmed by separate LVGL rendering and the browser.
- MCU was left on the saved home screen, `preview=false`. Diagnostic
  navigation commands are not counted as verification of physical touch presses.
- An additional normal reboot changed `boot_id`; entry `shell`, saved project
  revision, and sizes of all three pages 800×408 were preserved.
  The web UI automatically reconnected and resumed live data without reload.
  Remaining HTTP worker stack after acceptance: 5,828 B.

Private addresses, identifiers, raw logs, and snapshots are stored only in ignored
`local/`. NTP settings, sibling applications, and Bluetooth were not changed.
