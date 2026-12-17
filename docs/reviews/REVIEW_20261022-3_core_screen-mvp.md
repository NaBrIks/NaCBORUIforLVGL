# First Screens and Components MVP Verification

[Русский](REVIEW_20261022-3_core_screen-mvp.ru.md)
Date: 2026-10-22. Project: `../lvgl-cbor`. LVGL 9.6.0. This is a verification of sources, browser, native LVGL, and ESP32-S3 build; new firmware was not flashed to the board.

## What Was Verified

| Check | Result |
|---|---|
| `npm test` | 181 tests, all passed; including screen codec and ABI immutability |
| `tools/test_native.ps1` | Previous StyleRuntime and new ScreenRuntime passed on real LVGL/TinyCBOR |
| `npm run build` | Vue/Vite production build succeeded |
| `node tools/pack_assets.mjs` | Built website assets prepared for the testbed |
| `tools/build_s3.ps1` | ESP32-S3 build succeeded; latest check 49.08 s |
| Browser `http://127.0.0.1:5298/?sim=1` | MVP Flex opened, tree and three cards visible; CBOR compilation succeeded, 1510 bytes |
| Property API | In native both macros equal 0; in S3 `CONFIG_LV_USE_OBJ_PROPERTY` is disabled, NAME prohibition is additionally enforced by C++ `#error` |

Native checks cover manual placement, Flex/grow/column, Grid/FR/span/stretch, nested containers, shared styles and states, widget parameters, preservation of borrowed points/tracks after CBOR release, failure without replacing the previous tree, and destruction.

The same component description was mounted twice with independent IDs and state. Nested `mount()` of another owner is invoked from a real `LV_EVENT_CHILD_CREATED`; recursive replacement of the same owner is rejected with `runtime_busy`. Executed 50 repeated replacements, deletion of external parent, restoration of previous standalone screen, and already-deleted fallback scenario.

Error packets test CBOR truncation, unknown opcode/signature/ABI/resources, duplicate IDs, non-empty bindings, flag conflicts, ranges, depth, and invalid Grid/subgrid. This is not a heap exhaustion test: recovery after fatal LVGL/STL OOM is not guaranteed yet.

## S3 Artifact

- `examples/s3_style_lab/.pio/build/s3/firmware.bin`: 1,419,920 bytes.
- SHA-256: `2DEC9A13A6B4CA7870CC9A195C84C71BE99526B896BA8877A57B163E487184F0`.
- Static RAM per linker report: 140,160 / 327,680 bytes, 42.8%.
- Flash per linker report: 1,419,520 / 5,242,880 bytes, 27.1%.
- These are figures for the full testbed firmware, not a standalone executor and not a runtime heap measurement.

PlatformIO 6.10 did not track the component's root CMakeLists from EXTRA_COMPONENT_DIRS. The build helper now clears only the example's configure cache if the component source list is newer. The new sources were included in the final build. LVGL 9.6 emits two deprecated warnings for compatible `lv_obj_add_flag/remove_flag`; they were not suppressed.

## Result Boundaries

Added core, numeric call tables, and `/screen-ws` with a bounded queue on the MCU; LVGL is called in the UI task. Testbed transport allows packets up to 3584 bytes. Real WS ACKs, dynamic memory usage, and LCD display of this firmware have not been tested yet.

The website simulator performs CSS approximation and compilation, not LVGL. Verification screenshot: `../../local/screen-mvp-preview.png`. Packets/examples and file map are described in the [guide](../readme_screen_runtime.md).
