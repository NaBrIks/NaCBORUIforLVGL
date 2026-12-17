# T-Display-S3: Firmware and Hardware Check — 2026-10-30

[Русский](REVIEW_20261030_examples_lilygo-t-display.ru.md)

Verified a real LilyGO T-Display-S3 with color ST7789: ESP32-S3, 16 MB flash, 8 MB PSRAM, landscape area 320×170. Model confirmed by the owner; chip and MAC verified immediately before flashing. With the owner's permission, a full erase was performed, followed by flashing the bootloader, partition table, and application. Hashes of all three flashed images were verified with esptool. Other boards and NTP settings were not changed.

## Implementation

The new independent MIT example is in `examples/lilygo_t_display_s3`. ST7789 parameters and pinout are taken from the [official MIT LilyGO example](https://github.com/Xinyuan-LilyGO/LilyGo-Display-IDF/blob/master/main/display_s3.c); the notice is preserved in `NOTICE`. The adapted GPL driver of the large RGB display and web shell are not included in this target.

There is no reimplementation of the engine. Existing `ProjectService`, `ScreenRuntime`, `StyleService`, `DataRegistry`, and LVGL 9.6.0 dispatchers are used. Appearance schemes and the DemoData generator were moved to `examples/common` and compiled from the exact same sources on Windows and MCU. The Windows adapter only reads the file into owned `ProjectBytes`; MCU uses a ROM span. Style preparation and switching remained shared. Fonts and popup padding are configured by the platform separately from colors.

The JSON project and palette catalog are compiled by existing PC codecs into CBOR. Project size is about 10 KB, the four-scheme catalog is about 9 KB. The application loads them from ROM. No JSON parser was added to firmware. User scheme selection on MCU is stored in RAM; Home / Cream opens at startup. Windows persists its selection via its separate existing mechanism.

## Layout and Controls

The layout was designed for 320×170, without scaling down the 800×480 Windows image:

- status bar — 18 pixels;
- shared child page container — 320×124;
- full-width bottom buttons — 28 pixels.

Home shows speed, arc, generator, counter, buttons, and bar. Controls contains checkbox, slider, dropdown, textarea, line, and image. Schemes selects Light / Cream / Emerald / Dark (with UTF-8 scheme titles `"Светлая"`, `"Кремовая"`, `"Изумрудная"`, `"Тёмная"`). In total, all 12 types of the current contract are represented. The checked state of the selected navigation button is driven by the existing composition executor; no extra navigation model was added.

GPIO0 switches pages, GPIO14 switches schemes. Touch is not assumed. Built-in Montserrat and English labels are used for the compact demo; Windows Segoe UI is not copied into firmware. Metadata and registry values preserve UTF-8, including the Russian scheme names.

## On-Device Verification

Acceptance transport is USB Serial/JTAG. Input: LE32 length and CBOR, up to 4096 bytes; receive buffer is fixed at 4100 bytes. Commands run in the LVGL task and delegate work to existing services. Diagnostic JSON responses are separated by the `@ui` marker. This is a local test adapter, not a new HTTP/MCP server. The application does not start networking, Bluetooth, or NTP.

`examples/lilygo_t_display_s3/tools/hardware.mjs` on the real board — PASS:

- autonomous CBOR speed publishing, sequence growth, and real LCD transfers;
- 42.5 in the label and rounded 43 in the arc, button event, and counter;
- all four palettes, neutral OFF and themed ON switch states;
- writeback for checkbox, slider, text input/deletion, and dropdown selection;
- actual bounds of all components relative to their parents across the three pages;
- scheme selection buttons and preservation of the previous scheme on an invalid ID;
- retained Home instance and continued source updates while the page is hidden;
- all sources known, `bindingErrors = 0`.

The negative test for an unknown scheme intentionally increments `rejectedEvents`; this is an expected action rejection, not a binding error. During acceptance, a defect in the Python bridge was found and fixed: its JSON stdout depended on the Windows code page. Now the response is ASCII-safe, and the test checks the exact Russian name of each scheme after a full CBOR → MCU → USB → host round-trip.

Camera confirms real output, orientation, color of the enabled switch, readable labels, and changing speed. The owner also confirmed the real appearance of the device. Exposure/focus are restored after each shot. Original photos and logs with device identifiers remain ignored.

After negative tests, the board was restarted separately without re-flashing. Across check reads, `sequence` grew from 7 to 1689, LCD transfer count from 18 to 4100; all 9 sources are `known`. After startup, `bindingErrors`, `queueDropped`, and `rejectedEvents` are 0, `lastError` is empty. The board was left on Home / Cream with the autonomous generator running.

## PC Verification

After extracting shared modules, the MSVC Release Windows target built cleanly.
`test-window.mjs` — PASS: the previous 12 types, four schemes, states, events, reload, cache, settings persistence, and exit without window activation.
`test-preview.mjs` — PASS: the same compact JSON/CBOR project, three pages × four schemes, real coordinates, and real LVGL snapshots in hidden windows. OS mouse/keyboard input was not sent.
Full JS suite — 308 tests PASS; `contract:check` — PASS, ABI unchanged.
Re-ran all groups of `tools/test_native.ps1`, including styles, data/events, bindings, project storage, and composition lifecycle.
The working Windows player was updated with the tested EXE, staging/installed file hashes match; the application was launched without activation with the saved user scheme. SeMaps descriptions were updated via MCP and saved, `unsaved=[]`; `semaps check` — no issues.

The following illustrations are Windows LVGL snapshots of the same compact project, not photos of the board:

![Home 320×170](../images/lilygo-cream-home.png)

![Controls 320×170](../images/lilygo-cream-controls.png)

![Schemes 320×170](../images/lilygo-cream-schemes.png)

Build and reproducible acceptance commands: [example README](../../examples/lilygo_t_display_s3/README.md).
Theoretical limits and further development questions: [schemes analysis](REVIEW_20261029_examples_appearance-schemes.md).
