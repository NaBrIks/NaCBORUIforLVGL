# Project, ProjectService, and Editor Verification

[Русский](REVIEW_20261022-5_core_project-service.ru.md)
> The MCP results in this report apply to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


2026-10-22. Work in `lvgl-cbor`; without commit or publication.

## Implementation

- Full JSON/CBOR projects: manifest, named screens, and shared styles. Shared PC codecs validate references, dependencies, and device catalog.
- `ProjectService`: const/file base + one RAM/file changes layer, loading screen by name, separate preview, explicit write, and revision control. File adapter uses two verified generations; mounting and paths belong to the application.
- Optional HTTP API and standalone host MCP share one ProjectClient. By default, MCP allows read; preview and write are enabled independently.
- First page "Project": MCU commands at the top, working copy settings and file separately. Service reports permissions, base/changes, and storage list. Testbed base is in firmware, changes in RAM; FS/SD are not configured, card presence is not checked.
- Styles: list on the left, select/add/copy/delete, context menu; top selector removed. A style in use cannot be deleted; renaming updates shared and screen references.
- Component tree: visible icons, context menu with component catalog and styles, drag-and-drop before/after/into container, forbidding moving root and cycles. All changes remain a draft until explicitly saved.

## Checks

- 249 JS tests and 6 MCP tests; native LVGL/TinyCBOR regression including ProjectService. `npm run contract:check` passed; style ABI v2 and screen ABI v3 were unchanged.
- Natively verified: ROM borrowing, overlay/reload/reset/deletion, fixed and read-only policy, revision conflict, write refusal without publication, previous file generation after corrupting the new one, independent preview, and saving without switching the LCD. File tests were performed on PC; hardware SD was not tested.
- In browser: opening from MCU, explicit save with API check, JSON/CBOR export/import; files compile to identical CBOR. In the exported project, the native component, attached style, and moving `message` inside `obj_1` are preserved. JSON 3150 B, CBOR 1083 B.
- In browser verified: styles list, copy/rename/select, right-click add `obj` and attach style. Real drag-and-drop changed `message` aria-level from 2 to 3. Checked Cream/Nano and Dark/Nano.
- S3: 8 hardware checks, project 9485 B. Preview does not save; save does not change display; full readback matches; stale revision and incomplete/duplicate transfer are rejected; screen loads by name. Verified depth 12 with a native component and compound argument array.
- On the same S3 after that, 32 screen applications and one style application passed via real MCP stdio. Boot ID remains `s3-c24d6a7f`.
- All 8 embedded files matched the device byte-for-byte: raw size 518447 B, gzip in Flash 178059 B.

## Hardware Setup

COMx, ESP32-S3 rev0.2, MAC `02:00:00:00:00:01`, Flash 16 MB, PSRAM 8 MB. Live partition table was checked against built one; only app written at `0x10000`, hash verified. BIN 1534624 B; SHA256 `f7b735ae830adc5f8ff47ad41c578be669f98a78a4df712b2b1c6d1e060f704a`. IP `192.0.2.1`. Before entering bootloader, the current RAM project was read out; after flashing, restored with original revision `62e44a9d57b6ae23`. Its saved main screen was kept on display and photographed with a USB camera; camera exposure restored.

## Stack and Fixes

Early runs revealed an HTTP task panic. Handler stack frames were reduced: shared input 928 → 352 B, transfer 1280 → 896 B. INFO JSON is built in a separate noinline function before sending: info frame 1856 → 80 B. Bounds checking of nested CBOR in ProjectService uses a bounded cursor stack instead of recursive C++ frames. Save returns the revision of its commit under mutex. During an intermediate network run there was a timeout without reboot; the final run of 8 checks and the next MCP run completed without failures or boot ID change. Measured minimum free stack of the HTTP task after these checks: 472 B. This is a result of specific runs, not a guarantee for arbitrary load.

## Module Exclusion

| Profile | BIN, B | ProjectService symbols | ProjectApi symbols |
|---|---:|---:|---:|
| s3 | 1534624 | 49 | 79 |
| s3-no-project-api | 1520112 | 38 | 0 |
| s3-no-project | 1504576 | 0 | 0 |

All profiles have the same set of embedded assets. Check performed via Xtensa ELF/nm, not just config flags. Disabled profiles were not flashed. UI files-only/css-only/minimal were built separately; disabled JS/CSS chunks are absent.

## Local Evidence

`local/project-hardware.json`, `project-hardware-trace.log`, `project-mcp-hardware.log`, `project-final-device.json`, `project-restored.json`, `project-module-symbols.json`, `project-ui-files.json`; screenshots `project-page.png`, `project-styles-list.png`, `project-tree-menu.png`, `project-component-icons.png`, `project-lcd.jpg`. These files and builds are ignored by Git.
