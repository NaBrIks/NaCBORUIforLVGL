# Migration to LVGL 9.6.0

[Русский](REVIEW_20261021_contracts_lvgl-9-6-abi.ru.md)
2026-10-21. Official [v9.6.0 release](https://github.com/lvgl/lvgl/releases/tag/v9.6.0), published on September 16. Previous reports with LVGL 9.4 are historical results; their measurements have not been renamed.

## Sources, Table, and ABI

- Managed component pinned to 9.6.0; `dependencies.lock` updated. Official component sources were not patched.
- The generator now reads public headers from `include/lvgl`; bodies of compound style-setter functions are read from `src/misc/lv_style.c`.
- [New matrix](../style_matrix_lvgl_9_6.html): 129 properties, 303 functions, 75 signature groups. By family: shared 138, local 138, helper 21, generic 6. Tabs, merged headers, parameter count column, and C signatures are preserved.
- Added blur radius/backdrop/quality, drop-shadow radius/offset X/Y/color/opacity/quality, and text-leading-trim. Editor fields and enum lists are generated from the new contract.
- All previous 128 shared indices and 26 signatures are preserved. New methods 128–137, signatures 26–27. Shared numbers in HTML were verified against the wire contract. Old enum constants did not change.
- [ABI ADR](../adr/ADR_20261021-2_contracts_append-only-style-abi.md): new numbers only at the end, removed entries stay retired; numbers are not reused. The generator and tests check the fixed registry. The rule was added to the documentation for future bindings.
- Contract SHA256: `b475331f48a550a852c487edd9c6df9ccbaf8d3e088973b3f1d8577205f6d16d`.

## Checks

| Check | Result |
|---|---|
| `npm test` | 156 tests, 0 failures: all methods, ABI, types/ranges, editor, WS recovery |
| Native MSVC Release | PASS, real LVGL 9.6.0/TinyCBOR; additionally verified new indices 128/137, signatures 26/27, blur/drop-shadow/text-leading-trim getters |
| Production frontend | PASS, embedded assets updated |
| ESP32-S3 ESP-IDF 5.4.0 | PASS, new managed component; INFO obtains version from LVGL_VERSION_* instead of a manual string |
| Real S3 | COMx, MAC `02:00:00:00:00:01`, app-only 0x10000, Hash of data verified |
| HTTP INFO after final flash | `lvgl: 9.6.0`, IP `192.0.2.1`, contract matches, boot `s3-881c657e`, received/applied 2/2 |
| Web UI after restart | HTTP online / WS online automatically, saved style restored without manual Connect |
| LVGL readback | X40/Y260, W420/H150, border15; bg `#0e15cd`, text `#06feed`, border `#ffcc00`, frame 256 |
| IP on LCD | USB log confirms `LCD IP: 192.0.2.1`; label is separate, on top layer |

Final firmware.bin: 1,351,472 bytes, SHA256 `f122c602ac2444b91b00c3a2335c65ce92ac05f897ef384a52ac3f591f216430`. NVS and partition table were not overwritten. `tools/build_s3.ps1` was added for the build: component manager 2.5.2 is installed in a local project directory because the old version does not parse `$CONFIG{...}` from the new manifest. Python packages of the neighboring project were not updated. Deprecated color depth/memory/assert settings were replaced with 9.6 settings.

The embedded browser forbade viewing `file://` for the new HTML table. Its structure, API coverage, and shared-signature match were verified programmatically; a visual check of the 9.6 table itself was not performed. The web editor was verified in a browser, including the new enum fields. The verification screenshot is stored outside public documentation.

The new graphic effects were not visually verified on the LCD: the native test confirms property write/read, not rendering of every effect on every widget. The demo's resource limits remain the same. Bindings remain in design. The testbed still requires an exact contract hash match between browser and MCU.
