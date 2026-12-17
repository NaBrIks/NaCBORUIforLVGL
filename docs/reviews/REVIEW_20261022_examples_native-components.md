# Verification of Three Named Native Components — 2026-10-22

[Русский](REVIEW_20261022_examples_native-components.ru.md)
Historical verification of the first version with composite panels. After reviewing the photo, the owner refined the requirement for complex custom graphics. Current examples: `lab:signal`, `lab:speedometer`, `lab:radar`; see [new verification](REVIEW_20261022-2_examples_native-graphics.md). Sizes, SHA, and photo below refer to the first version.

Owner request: three distinct components with handlers, discovery and insertion from the browser via the S3 catalog, LCD output, and a photo. Changes are not committed and not published to Git.

## Implementation

`lab:signal` (256, `signal-1`), `lab:reservoir` (257, `reservoir-1`), `lab:process` (258, `process-1`). Catalog and factories are in `examples/s3_style_lab/main/native_widgets/`. Examples are registered by the application via the shared runtime registry; each instance has its own state and internal LVGL tree.

Shared screen ABI v3 and style ABI v2 were unchanged. On the MCU there are no new method tables or JSON schema parsing: the selected handler reads a scalar, tuple, or array of nested tuples directly from CBOR. Metadata is intended for the PC compiler/editor.

In the browser, names, labels, ABI, IDs, and method parameters are taken from the board's `/api/capabilities`. Added generic visual argument fields, native component frame with size, and saving the catalog for offline draft recovery. Sending still checks current capabilities. Visual check discovered category stretching due to long text; fixed. Stage fields and all numbers are visible without horizontal scrolling in the native category at its 433 px width.

## Automated Checks

- `npm test`: **236 / 236**.
- `npm run contract:check`: source ABI and generated contracts match.
- `tools/test_native.ps1`: the three main executable LVGL/TinyCBOR suites and the new components suite passed. New checks: scalar/tuple/nested array; shared root styles; 100 screen replacements; text lifetime after destroying input buffer; full tree deletion; unregistering with live instance, rollback, and re-registration; catalog revision.
- New separate `native_widget_disabled_tests`: with `LVGL_CBOR_DEMO_NATIVE_WIDGETS=0` there are no registrations. Strings `lab:signal`, `lab:reservoir`, `lab:process` are absent from the EXE. This is a native check of module exclusion; a separate S3 firmware with disabled examples was not flashed.
- C++ publishes the actual catalog of three components to a file; Node compiles and decodes back a screen using that exact catalog.
- MCP: **5 / 5** regression tests.
- Production Vue/Vite and S3 ESP-IDF/PlatformIO built successfully. Deprecated add/remove flags warnings in the existing shared executor remain; new code uses `lv_obj_set_scrollable`.

## Board and Firmware

Re-identified COMx, ESP32-S3 rev0.2, MAC `02:00:00:00:00:01`, Flash 16 MB, and PSRAM 8 MB. Live partition table was read and compared with the current build, including the `0xFF` tail. Only the application was written from `0x10000`, hash verified by esptool.

Final BIN: **1,479,200 B**, SHA-256 `634ab1102217120e9da3aca8f80ccdc923d63a912ae2807e235bf47678656c68`.

| Metric | Before this task | With three components and UI |
|---|---:|---:|
| Flash per PlatformIO | 1,465,392 B | 1,478,796 B |
| Static RAM per PlatformIO | 140,584 B | 141,144 B |
| Web-assets, gzip in Flash | 155,901 B | 159,642 B |
| Web-assets, raw bytes | 444,026 B | 455,516 B |

This is a comparison of two local builds on the current branch, not HEAD. Dynamic memory of individual factories was not measured here.

After final flash, IP `192.0.2.1`, boot ID `s3-2c0a2147`. `check_embedded_assets.mjs`: all **8** served files matched `frontend/dist` byte-for-byte.

`native_widget_hardware.mjs`: **24 variants + final demo** via real HTTP/capabilities/CBOR WebSocket; all lamp states, instrument range/level/alarm, overall mode, and parameters of each stage were varied. No reboots occurred. Final ACK: 5 description nodes, 5 styles, 40 operations, bounds 800×480. Internal native children are not included in the description node count.

## Verification via Browser and LCD

At `127.0.0.1:5298`, verified fetching the three names from the board, inserting each component, enum selection, editing tuple and nested bool/numbers, rejecting `min > max` and progress 101%, and restoring the screen after reload. JSON was imported into a new test screen; previous documents were preserved. Screen was applied to MCU via the editor button.

Saved `native_components.cbor` (**693 B**) from the UI; then loaded it into a separate new screen in the editor opened **directly from the S3**. Application confirmed by ACK "5 objects, 40 operations". Neither editor console has warnings/errors. Method catalog and frames are visible in the production editor served from the board.

Demo left on the LCD: FEED PUMP P-17 / RUN; BUFFER TANK T-04 / 72%; line INTAKE 82%, FILTER 64%, OUTPUT 38%, AUTO/RUN. USB camera physically confirmed the content. Photo: `local/native-widgets-lcd.jpg` (1280×720). Hardware camera exposure was temporarily reduced for the shot; original camera mode was restored. Image was not retouched.

Artifacts: `local/native-widgets-hardware.json`, `local/modules-device-assets.json`, `local/s3-deployment.json`, `local/native-widgets-*-tests.log`, `local/native-widget-fixtures/demo.json` and `.cbor`. Guide: [readme_native_components.md](../readme_native_components.md).
