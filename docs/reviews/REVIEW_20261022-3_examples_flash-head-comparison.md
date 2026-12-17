# S3 Firmware and HEAD Comparison — 2026-10-22

[Русский](REVIEW_20261022-3_examples_flash-head-comparison.ru.md)
Comparison baseline: `5370cf9ae2fb2bbe60cb12843523d10737187516` (`Initial commit`). Current variant — working tree with screen ABI v3, styles v2, and runtime registration of custom components. This is a comparison of the entire working tree against HEAD, not just the latest edit.

## Builds and Size

HEAD was exported to `local/compare/lvgl-cbor` and built with its own web-assets. Both builds use the same dependencies, toolchain, LVGL 9.6.0, and sdkconfig (no string differences found in full sdkconfig). The old firmware was not flashed to the device.

| Metric, bytes | HEAD | Current | Change |
|---|---:|---:|---:|
| Flash, PlatformIO report | 1,476,592 | 1,450,216 | −26,376 (−1.79%) |
| `firmware.bin` file | 1,476,992 | 1,450,624 | −26,368 |
| Static RAM | 140,512 | 140,584 | +72 |
| Code and rodata from `liblvgl-cbor.a` | 87,415 | 66,619 | −20,796 (−23.79%) |
| Dispatch tables | 4,648 | 552 | −4,096 (−88.12%) |
| Embedded compressed HTTP assets | 139,750 | 141,105 | +1,355 |

The library contribution was calculated from linker map input sections without debug sections or alignment. This is not the size of the entire firmware. Tables were measured by ELF symbols: previously 3,864 bytes of style descriptors, 640 bytes of component method descriptors, and 144 bytes of class table; now 552 bytes of style pointers. Component dispatch remained in switch machine code; its cost is not zero. `style_dispatch.cpp.o` itself shrank from 20,445 to 7,553 bytes of code and rodata (−63.1%).

## Sources and Complexity

Text size normalized to LF. Lines of code counted without blank lines and comments; this is not a cyclomatic complexity metric.

| Group | HEAD | Current |
|---|---:|---:|
| Handwritten core C++, bytes | 57,150 | 56,534 |
| Handwritten core C++, lines of code | 1,516 | 1,493 |
| Generated `style_methods.inc` + `widget_methods.inc`, bytes | 60,012 | 16,806 |
| Handwritten demo firmware C++, bytes | 25,453 | 26,951 |
| Handwritten PC codecs JS, bytes | 29,280 | 35,717 |

Handwritten core C++ barely shrank; together with the demo it grew by 882 bytes (+1.07%). Generated dispatch decreased by 72%. The demo received preview adaptation to the command stream; PC codecs received additional processing and checks.

Previously, the executor stored descriptors with signatures, argument types, names, validators, and phases; pre-built WidgetCall and generic WidgetArguments; and checked operation validity and layout on the MCU. Now styles are invoked via pointer arrays by signature, the component handler is selected on creation, and nested commands are executed by cursor. Generic call models and vectors of pre-parsed commands were removed. Semantic checks and operation ordering are formed by the PC. Parsing, ABI, resource, and memory limits remain on the MCU.

Runtime registration of custom native components was added. Lifetime management of objects, strings, points, resources, and rollback on error are still needed. Therefore, reducing intermediate stages does not imply proportional reduction of all sources. Speed and dynamic heap memory were not measured in a paired experiment; this report does not claim numeric speedup or heap savings.

## Flashing and Device Verification

Before flashing, re-identified COMx, ESP32-S3 rev v0.2, MAC `02:00:00:00:00:01`, flash 16 MB. Read partition table matched the built one; application starts at `0x10000`, slot `0x500000` bytes. Only the application was written; bootloader, partition table, and NVS were not overwritten. Esptool confirmed data hash.

Current firmware.bin: 1,450,624 bytes, SHA-256 `3545722df80a7dd50bdc575e46207980467e1fcf04f83d6ca3c4ddb3bba42a4c`.

After restart, the device is reachable at http://192.0.2.1, LVGL 9.6.0, screen ABI 3, style ABI 2. Verified 14 component switches and 26 screen loads/replacements; one packet with an invalid ABI was rejected as expected. No reboots occurred during the smoke test. All three HTTP assets matched the current build byte-for-byte.

The physical LCD image was not visually evaluated in this check.

## Local Evidence

- `local/firmware-head-comparison.json`: ELF/map, sizes, SHA-256 of both builds.
- `local/source-head-comparison.json`: source groups and per-file data.
- `local/compare-s3.log`, `local/cursor-s3-build-final.log`: build logs.
- `local/s3-deployment.json`, `local/s3-live-serial.log`: flashing and serial.
- `local/cursor-device-verification.json`: ABI and HTTP assets.
- `local/cursor-device-component-smoke.log`, `local/cursor-device-screen-smoke.log`: hardware protocol smoke.

Evidence files are in the ignored local folder and are not included in Git. Sources are not committed or pushed.
