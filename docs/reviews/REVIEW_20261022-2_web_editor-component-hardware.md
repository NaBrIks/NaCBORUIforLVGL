# Editor and Component Selection on Real S3

[Русский](REVIEW_20261022-2_web_editor-component-hardware.ru.md)
Date: 2026-10-22. Project: `../lvgl-cbor`. After explicit owner permission, firmware was flashed to Waveshare ESP32-S3-Touch-LCD-7 Rev1.2.

## UI Changes

- Screen tree is on the left spanning full working height. Properties are in the next column, preview is on the right. Panel scrolling is independent, with two width splitters: tree/properties and editor/preview.
- Widget data, flags, sizes, and layout use shared `CornerFrame` visual levels. Special size and layout editors are preserved when filtering regular styles.
- `PreviewActions` contains the single apply, auto-apply, and check bar for both modes. Auto-apply for screens is disabled by default; accumulated edits are sent after ACK.
- Mouse wheel also works in `%` units: 60 → 61 and 50% → 51% verified via real browser input. Properties scroll position stayed 0. Shift sets step 10. `content` and partial input are not converted to an arbitrary number.
- Labels rendered on the LCD by examples and new widgets use Latin characters. Saved user documents were not rewritten. Example metadata in the editor remains in Russian.
- In the reference guide, family and type/role are merged; merges are recalculated when filtering. For constants, widths in the tested viewport: 100 / 125 / 340 px and remaining width for explanation. Empty Setter/Getter are hidden outside the properties tab.
- Constants received Russian explanations. A brief Russian note on operation and parameter was added for functions; this is not a literal translation of the full LVGL comment. Original English comment is preserved in the JSON inventory; exact signature and source link are available in the table.

## Transition from CSS to Widget on MCU

`/component-ws` accepts the same numeric screen CBOR. Shared queue of `/screen-ws` and `/component-ws` remains bounded to two packets; LVGL is called only in the UI context. There is no additional large queue for preview.

`component_preview.cpp` creates an instance via `ScreenRuntime.mount()`, moves the `StyleRuntime` binding to the `sample` node, and preserves named styles, copy/merge, and slots. A failed replacement restores the previous binding. Deleting the object clears the weak StyleRuntime handle.

The browser waits for creation of the latest selected kind before sending its style. An ACK from another editor and reconnection clear the local up-to-date flag of the physical object; the next edit first restores the kind selected in this tab. This is not a collaborative editing mechanism: the physical LCD has a single current preview object.

## Checks

| Check | Result |
|---|---|
| JS | 184 tests PASS, including `%`, waiting for latest type, id/ABI check, cancellation, and replacement by another editor |
| Native LVGL | StyleRuntime and ScreenRuntime PASS; all 12 component classes, style preservation, failure with rollback, and external parent deletion |
| Frontend | Production build PASS |
| S3 | Release build PASS; only application written from `0x10000`, hash verified by esptool |
| Real screens | All six MVP + 20 replacements; invalid ABI intentionally rejected; no reboot occurred during the run |
| Real components | All 12 types and label → slider return; ACK contains actual bounds after LVGL layout and rendered frame counter |
| Browser → MCU | "Kind" selector created slider via the real device site; status "MCU created slider", frame 2550 |

Readback example when switching classes: for label `[132,135,96,98]`, for slider `[132,135,260,98]`. X/Y and minimum height from the edited named style are preserved; intrinsic size of a class may differ. This also shows why CSS approximation does not promise exact reproduction of the LVGL theme.

Serial port and MAC were re-checked before writing: COMx, `02:00:00:00:00:01`. Partition table prefix matched the built one; read sector padding is `0xFF`. Before the first write, the previous application was backed up; SHA-256 matched the previous deployment manifest. Multi-block USB read dropped out; the backup was obtained by reading individual sectors. Bootloader, partition table, and NVS were not reflashed; no other board was affected.

Logs and data are in ignored `local/`: `component-preview-native-final.log`, `screen-layout-js-tests.log`, `screen-hardware-smoke.json`, `component-preview-hardware.json`, `component-preview-final-flash.log`, `component-preview-info-final.json`. Hardware runs were executed on the same C++ core; subsequent flashes updated the embedded site. `screen_received/applied` in the testbed count the shared queue of screens and individual components; one rejection in the test run was caused by an intentionally invalid ABI.

Actual device URL: `http://192.0.2.1/`. The portal contains links to the local editor and S3. `LV_USE_OBJ_PROPERTY_NAME` is disabled, bindings are not implemented; INFO returns both capabilities as false. Protocol, LVGL objects, and refresh call were verified; screenshots below show the web UI, not a photograph of the physical LCD. Visual accuracy of all widgets and long-term panel stability are not claimed.

!Shared panel and confirmed Slider (local artifact, not published)

!Reference guide with Russian explanations (local artifact, not published)

## Final Artifact

BIN: 1424896 bytes; application 0x10000…0x16be00.
SHA-256: 51c3320bbbb2a41e11d3d0a555131015ce0b718f69b38bdf86e554473169f46c.
Static RAM: 140,312 / 327,680 bytes (42.8%); linker Flash: 1,424,488 / 5,242,880 bytes (27.2%).
After final flash: LVGL 9.6.0, IP 192.0.2.1, boot s3-70fe2164, component_preview=True.
