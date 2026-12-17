# Native Speedometer and Radar — Verification 2026-10-22

[Русский](REVIEW_20261022-2_examples_native-graphics.ru.md)
Owner clarification: a complex custom component must show its own non-trivial graphics. Instead of the first two composite panels, `lab:speedometer` and `lab:radar` were implemented. The simple `lab:signal` was kept. [First version](REVIEW_20261022_examples_native-components.md) remains historical.

## Real Graphics on MCU

- `speedometer.hpp`: custom `LV_EVENT_DRAW_MAIN` callback, 270° scale, 61 ticks, 13 numeric labels, green/red zones, triangular needle, hub, and digital readout. Methods set range, reading/unit, and redline start.
- `radar.hpp`: custom polar grid, range rings, compass, rotating beam with trail, and contacts with afterglow. Array of 0…8 contacts is read directly from nested CBOR. Instance timer with 100 ms period changes angle by 3°; `running` controls pause. DELETE removes the timer.
- `drawing.hpp`: shared LVGL Draw primitives. These two components do not consist of child standard widgets; PNG/SVG and PC frames are not used. The browser displays a bounding frame and forms from the board catalog.

Names/IDs/ABI: `lab:signal` / 256 / `signal-1`; `lab:speedometer` / 259 / `speedometer-1`; `lab:radar` / 260 / `radar-1`. Old IDs 257 and 258 were not reused. Shared screen v3 and style v2 ABIs were unchanged.

## Checks

`npm test`: **237 / 237**. Full native LVGL/TinyCBOR suite passed. New graphics test creates a real 800×480 RGB565 buffer, verifies presence of different colors in instrument areas and pixel changes as the beam rotates. Additionally verified scalar/tuple/contacts array, 100 replacements, text lifetime, tree/timer deletion, and runtime registration. Raster from LVGL itself is saved to `local/native-graphics-raster.png`.

On S3, **24 variants + final screen** were executed varying speed 0…230, redline, indicator state, array of 0…8 targets, radar mode, and initial azimuth. No reboots occurred: boot `s3-6b663d53`. This is a check of the native implementation before the latest browser-forms-only update; artifact `local/native-graphics-hardware-exercise.json`.

In the final embedded editor, verified compact contacts table, adding a fifth contact, editing and deleting, rejecting 360° azimuth, stopping and starting the radar, and confirming application. ACK: **5 description nodes, 5 styles, 42 operations**, bounds 800×480. Browser console has no warnings/errors.

Separately reproduced reload after an old native type disappeared from capabilities. Old drafts are preserved; a document invalid for the current board does not become executable. After replacing it with a new one, the warning clears. Catalog, parameter types, and methods were fetched from the live S3.

## Final Firmware and Physical Verification

COMx, ESP32-S3 rev0.2, MAC `02:00:00:00:00:01`, Flash 16 MB / PSRAM 8 MB were re-identified before writing. Live partition table matched the build. Only the application was written from `0x10000`, hash confirmed by esptool.

- BIN: **1,486,800 B**.
- SHA-256: `b88c021ea16c1173de71b24dd4ae0823c8f1fdced4facc836c6e6596db2b7626`.
- PlatformIO Flash: **1,486,392 B**, static RAM: **141,144 B**.
- Embedded 8 web files: **458,112 B** raw, **160,289 B** gzip in Flash. All 8 matched `frontend/dist` byte-for-byte.
- Final IP / boot: `192.0.2.1` / `s3-d2f23ede`.

Compared to the first panel version, the new BIN is **7,600 B** larger; static RAM did not change. These are build sizes, not a measurement of dynamic factory memory.

Left on LCD: RUN, speedometer **87 km/h**, and running radar with four targets. USB camera captured two different beam positions: `local/native-graphics-lcd-1.jpg` and `local/native-graphics-lcd.jpg`, both 1280×720. Physical LCD contents verified; rotation is visible from different angles in the two shots. Original camera exposure mode restored. Photos were not retouched.

Available import files `local/native-widget-fixtures/demo.json` and `demo.cbor`; guide [readme_native_components.md](../readme_native_components.md). Changes are uncommitted.
