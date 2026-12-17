# ABI v2 Executor Verification

[Русский](REVIEW_20261022_core_pointer-executor-v2.ru.md)
Date: 2026-10-22. Work was done in lvgl-cbor; firmware was not flashed to the board.

## Change

Method/WidgetMethod structs, generic Arguments/WidgetArguments, separate valid functions, property overlap detection, and phase sorting on the MCU were removed. Generators produce typed arrays containing exclusively pointers. ABI v2 has dense indices within signatures. Standard widget grouping is shared: 32 operations, 14 signatures. Styles: 138 operations, 28 signatures.

PC codecs perform semantic checks and preserve execution order in CBOR. Read integrity checks, index/factory/resource availability, storage limits, and ABI checks remain in the loader. Value handlers on the MCU do not validate allowed ranges or property combinations.

Runtime NativeWidget registration via the owning application's WidgetRegistry was added. Instances retain their registration and borrowed buffers. The catalog with descriptions is separated from call arrays and used by the PC.

## Results

- `npm run contract:check`: derived C++/JS/documentation match contracts.
- `npm test`: 208 tests passed.
- `tools/test_native.ps1`: three suites on real LVGL 9.6/TinyCBOR passed; standard widgets, Grid/Flex, instance isolation, replacement and deletion, shared style service.
- Native order test: Textarea with max_length=3 receives `abc` from `abcdef`; Slider with new range -200…200 receives 150 rather than a value clamped to the initial range.
- `example:meter` registered after creating ScreenRuntime. Verified shared numeric signature, unique `(int32_t, text)`, preservation of borrowed text after destroying input buffer, unregistering while object is alive, refusal of new creation, and refusal on different ABI.
- `check_native_extensions.mjs`: real capabilities JSON published by the C++ registry was used by the PC for reverse conversion and identical recompilation of the extension packet.
- `npm run build` and `pack_assets.mjs`: ABI v2 browser bundle built and packed.
- `tools/build_s3.ps1`: ESP32-S3 firmware built. Physical screen and flashing to the board were not tested in this task.

## Table Sizes

Checked with `xtensa-esp32s3-elf-nm -S --size-sort -C` on the ELF before and after the change. The previous ELF contained v1 descriptors; the new one contains v2 pointer arrays. Sizes of tables only, excluding strings, code, capabilities, and instance memory:

| Table | Before, bytes | After, bytes |
|---|---:|---:|
| Style methods | 3864 | 552 |
| Widget methods | 640 | 128 |
| Factories | 144 | 48 |
| Total | 4648 | 728 |

Table savings alone are 3920 bytes. Execution speed was not measured; these numbers are not an estimate of overall RAM consumption or speedup.

Local evidence: `local/dispatch-before-symbols.txt`, `local/dispatch-after-symbols.txt`, `local/dispatch-table-sizes.json`, `local/pointer-js-tests.log`, `local/pointer-native-tests.log`, `local/pointer-web-build.log`, `local/pointer-s3-build-final.log`.

Extension limitations: C++ registry, contract publication, and programmatic codecs are supported. An arbitrary visual editor form for a new native widget is not automatically built. Changing a component ABI requires a new ABI identifier for its registration. Registration binds existing machine code rather than loading it from a packet.
