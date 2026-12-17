# Data and Events: Implementation and Acceptance

[Русский](REVIEW_20261023_data_bindings-and-events.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

Date: 2026-10-23. The owner authorized implementation, agent work, S3 flashing, and camera verification. Before starting, related project chats were checked: their changes were complete; checkpoint `06ebe68d4834ed27b00c9b45bd614e20474f5d69` was created. No Git publications were performed.

## Adopted Model

The application registers typed sources and actions in its owned `DataRegistry`. Scalars, structs, and bounded arrays share common schemas, paths, and a publication mechanism. Snapshots own values; changes are committed in a batch via `flush()` on the UI task. Persistent application demand and screen subscriptions have separate lifetimes.

A project node contains `bindings`/`events`. Generic editor forms use the actual device catalog, including source/action/event schemas; there are no special branches for BLE or a specific native widget. Offline validation does not promise compatibility with the device. Restricted expressions do not execute JavaScript. Conditional styles use existing LVGL states/selectors.

The screen remains cursor ABI v3; common state/flag values were appended as 10/11 without renumbering. Styles remain v2. Data and actions are identified by symbolic UTF-8 names. When the strict fingerprint changes, the project is recompiled from JSON; old CBOR is not treated as compatible.

Details: [guide](../readme_bindings.md), [ADR](../adr/ADR_20261022_data_bindings-and-events.md), [contract](../../contracts/binding-api-v1.json).

## Verified on PC

- `npm test`: **269/269**, no skips.
- `npm run contract:check`: style v2, screen v3, binding v1, and derived capabilities are synchronized.
- `npm run build` and `tools/pack_assets.mjs`: succeeded; 8 files embedded.
- `tools/test_native.ps1`: full regression of LVGL/TinyCBOR, screens, shared styles, native registration, ProjectService/catalog, bindings, and BLE reducer passed.
- Real JS `encodeScreen` produces a fixture executed by the native LVGL test.
- Verified scalar/object/array roots, batch dependencies, Unknown/Stale, array shrinking, invalid CBOR/UTF-8, overflow/types, real valueBytes limits, setter rejection and widget rollback to the confirmed value, and reverse-event suppression.
- Verified **10,000** text argument updates without accumulation in the initialization buffer. This is a native argument-ownership check, not an ESP32 memory measurement.
- An additional independent review found and fixed unloading of the screen itself from an action, native setter, and native event reader. Subscriptions/handlers are removed before freeing nodes; subsequent events from the old generation are cancelled. Regression cases pass.
- A binding argument/method error known on initial load rolls back staging, preserving the old screen. If the value is still unknown, setter validation runs when it is received and the error is reflected in diagnostics.
- JSON import and a draft with an old screen fingerprint are recompiled after full validation of the alias model. The original copy of the browser draft is kept separately; an unknown style/native ABI is not substituted.
- Changing an array index preserves the following field path if it is valid under the element schema. Optional struct fields are enabled/removed explicitly; viewing an absent field does not write a dummy zero.
- Added cases for deleting a native object from a reader/setter and deleting the entire staging root from a native command/initial binding. Empty observer/defer callbacks are rejected.

Final S3 build succeeded: `firmware.bin` **2,166,416 B**, static RAM per linker report **95,320 B**. Image SHA256: `216b1130b413743e720ac7d4688e29b157e467badd5f97b8985c7feae7eaedae`. These are artifact/link sizes, not free runtime memory. The scanner adapter requires C++20, the unmodified external yabt utility requires C++23; the portable core remains C++17.

## Hardware Acceptance

Completed on the night of 2026-10-23, prior to the morning re-check. Live device: [http://192.0.2.1](http://192.0.2.1). The owner's local editor [http://127.0.0.1:5298/](http://127.0.0.1:5298/) was left running; isolated test tabs/server 5300 were closed.

The board was identified over live USB: ESP32-S3 rev0.2, COMx, MAC `02:00:00:00:00:01`, flash 16 MiB / PSRAM 8 MiB. Prior to migration, full Project CBOR/JSON, capabilities, and raw app/SPIFFS partitions with SHA256 were saved. The original four screens and six styles were also saved in `examples/s3_style_lab/project/preserved-project.json`.

The first update explicitly replaced app and the recompiled SPIFFS with the preserved project and added scanner. The partition table was verified byte-for-byte and not written; bootloader, NVS, and PHY were not written. Subsequent updates were app-only with MAC, partition table, and esptool hash verification.

During hardware debugging, the initial image reset during the standard PSRAM memtest. Temporarily disabling RODATA relocation localized the stage; the exact cause of the initial layout/board/SDK interaction was not determined. After fixing the memory configuration, the final image runs successfully with **FETCH_INSTRUCTIONS=y, RODATA=y, MEMTEST=y**. Boot after flashing and two more explicit reboots with a new boot ID and fresh radio stream were verified. Temporary IRAM/linker wrappers were removed; the SDK was not modified.

Simultaneous WiFi/Bluetooth also revealed shortages of internal memory and contiguous DMA blocks. The legacy `LV_MEM_SIZE_KILOBYTES=0` was replaced with a valid LVGL libc allocator selection; general malloc prefers PSRAM, while BT host and WiFi/LwIP use standard SPIRAM settings. The BLE controller reserves internal DMA memory after NVS and before display/network. This is an explicit example configuration, without an automatic memory policy. During checks, free internal memory was approximately 12 KB; this is a compact BLE/LCD example, not proof of capacity for an arbitrary application workload.

Confirmed results:

- **7 BLE scenarios:** actual bool/object/array catalog, confirmed GAP start/stop, fresh advertising reports, counter stop, LVGL `clicked` → Clear, shrinking the array to empty, rejection of read-only/wrong type/unknown action/bad CBOR, and restarting without rebooting or saving the project. `bindingErrors=0`.
- **8 ProjectService scenarios:** preview without save, explicit save without switching the display, **21,337 B** project via chunk transfer, exact readback, rejection of stale revision, named load, maximum declared nesting, and rejection of malformed transfer. After testing, the original project was restored and read back.
- Client timeout on `finish` of an explicit save is separated from normal requests: 60 s by default, configurable. A large SPIFFS commit may complete after a connection drop; the harness saves the original JSON before changes and recognizes its own written candidate during recovery. Server UI job timeout was not changed.
- Final saved project **12,957 B**, revision `c8b6b208e86787cd`: the previous 4 screens match in compiled packets, the previous 6 styles match in authoring data; entry remains `dashboard`. Our `ble-scanner` was added; its switch is styled using regular MAIN/INDICATOR/KNOB selectors, without editor branches.
- **8 embedded web files** matched the production build byte-for-byte: 573,561 B source, 192,220 B in flash.
- A real browser fetched the MCU catalog and project; changing path `[0,"address"]` → `[1,"address"]` preserved the field, explicit preview applied 46 objects and did not change the saved revision. In Cream/Nano and Dark, the 433px panel has scrollWidth 433px. Testing ran in separate tabs on 5300; the owner's draft on 5298 was not modified.
- Camera confirmed live addresses/RSSI/packets, visible switch, then `stopped`, empty table, and zero counters. Camera autofocus produced blur; manual focus 102 yielded a sharp shot of the active radio. Exposure and autofocus were restored to their original mode. Moving UI/IRQ to another core was not required.
- GT911 reports `touch_available=true`, `touch_errors=0`; **physical touch was not tested**. Injecting an LVGL event confirms the callback/action, not a finger on the glass.

Local evidence: radio (local artifact, not published), ProjectService (local artifact, not published), preservation (local artifact, not published), reboots (local artifact, not published), assets (local artifact, not published), firmware (local artifact, not published), JS (local artifact, not published), native (local artifact, not published).

!Live scanner on LCD (local artifact, not published)

!Stop and empty array (local artifact, not published)

!Generic binding form in Cream/Nano (local artifact, not published)

## Alignment with Refactoring Outcome, 2026-10-23

Per direct instruction from the owner, aligned with the "vgl-cbor 4 Astra refactor" chat: canonical checkout — `../lvgl-cbor`, branch `master`, checkpoint `06ebe68`. There are no additional pending edits from that chat after the checkpoint. Bindings are already integrated on top of its ProjectService/catalog/editor in this shared working tree; no separate application, branch, bootloader, or second storage layer is created.

Added an explicit interface test in `tests/native/projects.cpp` with project CBOR fixtures from the real JS codec: named screen load with object-path binding and deferred action, screen replacement and cancellation of the old event, preview without saving, save without changing live bindings, full readback, and creating a new ProjectService from the exported project. Across all replacements demand remains 1, and becomes 0 when the service is destroyed. Generation and re-run of `project_service_tests` passed.

The existing real-stdio MCP test was extended with typed bindings/events across the whole project. Verified catalog from get_device, compile/decode, preview, save/readback, and rejection of unknown source/action before writing. MCP 6/6, JS 269/269, and files-only/css-only/minimal builds passed. No changes to production code or the contract were needed for this final check.

At 07:56 Yekaterinburg time, a separate acceptance check was performed via real stdio MCP and HTTP S3. Read the 12,957 B project with the previous 4 screens/6 styles and added ble-scanner; entry=dashboard, revision=`c8b6b208e86787cd`. Preview showed 46 objects / 464 commands without saving; BLE packets increased 2788→2825, the array contained 16 devices, bindingErrors=0. After verification, the display was returned to the previous dashboard. Local result (local artifact, not published).

At the start of this check, the old HTTP address was unresponsive. USB confirmed the same board; a diagnostic chip-id/reset without writing flash restored the WiFi connection, and DHCP again reported 192.0.2.1. The cause of the initial network unavailability was not determined. Application and filesystem were not reflashed, and the project was not overwritten. Editor 5298, which had been stopped, was restarted from the shared checkout.

The project, bindings, and MCP guides are synchronized: rules live inside screen nodes of the whole project, a single DataRegistry is passed to the existing ProjectService, and the editor uses generic forms. To configure rules: open project from MCU → screen → node → "Data and Events". Project operations remain on the "Project" page.

## Boundaries

The BLE example receives real advertising reports and stores up to 16 devices; eight rows are shown on screen simultaneously. GATT/pairing are not implemented. AD fields are parsed only for complete legacy PDUs: extended fragments are not reassembled and are not presented as a standalone payload. Address/RSSI/time/counters are available for extended reports as well.

Automatic replication of UI array rows, arbitrary scripts, and new TPMS/GNSS drivers are not part of the implementation. The previous TPMS/GPS values remain an explicitly marked demonstration. GT911 initialization, logical LVGL events, and actual physical touch are verified and described separately.

A one-time re-check was scheduled in this chat for 2026-10-23 08:00 Yekaterinburg time. It checks HTTP, boot ID, and fresh BLE stream without saving the project or changing the owner-selected radio state.

## Morning Re-Check, 2026-10-23 08:06 Yekaterinburg

Real GET `/api/info`, `/api/capabilities`, `/api/data`, and `/api/project?action=info` succeeded. Boot ID `s3-026fd978` matches the latest MCP acceptance at 07:56 and remains identical across measurements; uptime 927,649 ms. The earlier night boot is not used as the current baseline: the diagnostic reboot before MCP is explicitly described above. This confirms no new reboot during this interval, rather than continuous operation all night.

All three sources have state `known`, and scanning is already enabled. Over 5 seconds, real BLE packets increased **8,143→8,193**; the array contains **16 devices** with declared `maxItems=16`. `bindingErrors=0`, no new errors, `queueDropped=0`, radio `dropped=0`, radio error is empty. `touch_errors=0`; physical touch was not performed.

Saved revision `c8b6b208e86787cd` and selected dashboard were preserved. Radio commands, preview/save, and flash writes were not performed. A USB camera confirmed the previous TPMS/GPS demo dashboard was displayed; this is not a visual acceptance of the BLE table, because the screen was intentionally not switched. Snapshot taken with focus 102; original exposure and focus mode were restored by helper scripts.

Measurements: binding-morning.json (local artifact, not published). Snapshot: binding-morning-lcd.jpg (local artifact, not published). The one-time morning check is complete; its automation has been removed, with no daily repeats.
