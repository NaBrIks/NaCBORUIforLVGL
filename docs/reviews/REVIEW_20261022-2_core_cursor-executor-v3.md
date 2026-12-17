# Screen Cursor Executor v3 Verification

[Русский](REVIEW_20261022-2_core_cursor-executor-v3.ru.md)
Date: 2026-10-22. Work limited to lvgl-cbor. Board was not flashed; physical LCD was not verified with this build.

## Implemented

- Screen contract v3: 0 creates a component, 1…255 — shared operations, 256…65535 — local component methods.
- On creation, factory and handler are selected. Standard methods are called via switch, without shared signature arrays and without Method/WidgetMethod.
- Nested arrays are read by cursor. There is return to parent commands after a child, move to sibling, and empty body. There is no command tree in MCU memory; the ownership tree remains for cleanup/lookup.
- Styles are passed as a separate block to the existing ABI v2 executor. Its contract and SHA are unchanged.
- Runtime registration preserved; an extension type can be resolved by number or name. ABI is checked on creation, and the registration is retained by a live instance.
- Original declarative JSON, compiler value/order validation, Button.text roundtrip, and shared style service are preserved.
- Updated the S3 preview adapter, which previously read fields of the old wire tree.

## Checks

- `npm test`: 215/215.
- `npm run contract:check`: PASS.
- `tools/test_native.ps1`: three executables with real LVGL 9.6/TinyCBOR and C++ capabilities → PC compiler roundtrip check — PASS.
- Native scenarios: parent Label → Button → Label → parent setter → sibling; style block after children; empty body; depth 12; unknown/reserved opcode; missing/extra arguments; unknown type; v2 packet; errors after partial creation preserving the old screen; registration by name; unregister/re-register; extension handler not consuming an argument.
- Ownership: strings/points after input buffer release, references to shared styles, deletion/reparenting, independent instances, and reentry.
- The old free test mistakenly called `lv_obj_is_valid` on a deleted object. In LVGL 9.6 this is not a reliable check of a freed pointer. It now checks the actual DELETE event.
- `npm run build`, `node tools/pack_assets.mjs`: PASS.
- Final `tools/build_s3.ps1`: SUCCESS, 19.16 s; RAM 140584 / 327680 bytes; Flash 1450216 / 5242880 bytes.
- firmware.bin SHA256: `3545722DF80A7DD50BDC575E46207980467E1FCF04F83D6CA3C4DDB3BBA42A4C`.
- `git -c core.whitespace=cr-at-eol diff --check`: PASS.

Logs are in the ignored local folder: cursor-js-tests.log, cursor-native-tests.log, cursor-contract-check.log, cursor-web-build.log, cursor-s3-build-final.log.

## Result Boundaries

Old screen packets require recompilation; style remains ABI v2. Firmware contains matching embedded web-assets, but was not uploaded to the device. Build emits existing LVGL deprecation warnings for `lv_obj_add_flag/lv_obj_remove_flag`; these are not build errors. Execution speed benchmarks were not performed.

Declarative decode preserves programs produced by the compiler. Arbitrary programs with repeated setters or parent commands after children execute natively, but are rejected by declarative decode if the old JSON cannot express their order. A full visual editor for arbitrary native extensions was not added.
