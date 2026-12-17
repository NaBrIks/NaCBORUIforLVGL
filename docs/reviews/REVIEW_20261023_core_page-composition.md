# Verification of Nested Pages, Navigation, and Status Bar

[Русский](REVIEW_20261023_core_page-composition.ru.md)
Date: 2026-10-23. Working directory: `../lvgl-cbor`.

## Change

Implemented the owner-accepted tree of page instances: each instance owns its own objects, bindings, events, and children. Execution uses the existing screen v3 cursor executor; embed metadata has a separate composition v1 contract. Data remains in the shared owning application's DataRegistry.

Shared editor forms configure allowed embeds, entry page, sizes, and Release/Cache/Retain policies. Project graph is computed from the same references. Browser preview supports nested layout, transitions, selected tabs, and independent viewport; firmware cache is not emulated.

The optional example adds a regular `shell` page: 28 px status bar, 408 px content, 44 px bottom navigation across the full 800 px width. Existing pages keep the 800×480 design size and scroll inside the content area. Sources `system.network` and `system.clock` belong to the ESP-IDF application. SNTP is asynchronous: primary `pool.ntp.org`, standard fallbacks `ru.pool.ntp.org` and `time.google.com`, time zone `YEKT-5` (UTC+5).

## Checks Before Device

- 280/280 JS tests; production build and contract:check passed. Final JS bundle `index-3Te0Xb2T.js`; log `local/composition-js.log`.
- Full native suite passed: styles, screens, services, native components, ProjectService, bindings, BLE reducer, clock, and composition. Log `local/composition-native-full.log`.
- Composition verified for local ID isolation, release/cache/retain/LRU, initial value and resume snapshot, demand/events pause, cancellation of old deferred events, limits, cycles, teardown/reentrancy, and separation of save/display.
- An independent review identified replacement of a paused runtime re-enabling subscription. Public load/mount on an inactive runtime are now rejected; additional native regression passed after the fix.
- Browser model fixed for a cycle through the initial embed of a new page: the full ancestor chain is passed when building children. Regression is included in the JS suite.
- MCP: 6/6 tests.
- Final S3 production build passed: flash code/data 2,203,480 bytes, static RAM 96,896 bytes, application file 2,203,888 bytes. Log `local/composition-final-build.log`. These are build sizes, not a free memory measurement.
- ROM base CBOR SHA-256 remained `e6c577fced8c3c7b517a4838e848c5e45b3ba4a60e09c49a0bd699acbdaec4bc`; screen/style ABIs were not changed by this composition.

## Hardware and Browser Acceptance

Backup of full project before change: `local/composition-before.json`, device state: `local/composition-before-device.json`, previous firmware: `local/composition-before-firmware.bin`.

Verified in Chrome on a separate test origin `http://127.0.0.1:5300/`:

- opening the saved project from MCU: 6 pages, 6 shared styles, entry `shell`;
- container form with all three policies; changing policy and restoring initial value;
- regular event form `clicked → navigate(content, ble-scanner)`;
- switching browser-only preview to Bluetooth and selected button state;
- separate 800×300 viewport; after disabling "In container", document size is 800×480 again;
- `system.clock/localTime` source in the shared bindings form, without a dedicated clock editor;
- graph from entry to child pages. After visual inspection, the previous list-order layout was replaced with simple level-by-level BFS.

Screenshots: `local/composition-ui-editor.png`, `local/composition-ui-graph.png`. The browser shows layout and initial values; live data and native graphics are verified on the LCD.

Initial hardware check confirmed navigation, retain/cache reuse, release recreation, and suppression of events for a hidden BLE instance. Real BLE packets continued arriving, array is capped at 16 devices, bindingErrors=0. Erroneous navigation to an ancestor produced `composition_cycle`, pageInstance=0, preserved selection, and a red cross on the LCD (`local/composition-error-lcd.jpg`).

Saving the shell was confirmed by readback: revision `6c619acc862edd0e`, original screens/style preserved; `local/composition-saved.json`. A repeated app-only flash loaded the saved shell on startup. NVS, PHY, partition table, and SPIFFS were not reflashed.

In the first test, NTP was not confirmed within the allotted time, so it finished with an error rather than success. Separately there was one preview-transfer timeout: readback confirmed the previous display, and a repeated preview passed. NTP investigation and final hardware acceptance are recorded below.

## Time Diagnostics

Verified DNS, standard SNTP startup, and independent requests from the controller. Initially synchronization was not confirmed; a later check established an internet access restriction. After removing it, standard SNTP passed re-acceptance on clean firmware. See [time verification](REVIEW_20261023-3_network_ntp-time-sync.md).

## Summary on Final Firmware

Flashed only the application region `0x10000` on COMx, ESP32-S3 MAC `02:00:00:00:00:01`. Application SHA-256: `bc25be1eed384b261f676ae43b52d02684b1350157a4442c13b224ecfed09fb0`. Flash hash check passed; partitions/NVS/PHY/filesystem were not written. Artifacts: `local/composition-final-deploy.log`, `local/s3-deployment.json`.

On boot `s3-a383febc`, repeated `tools/composition_hardware.mjs` passed four consecutive stages:

1. Navigation of nested pages; reuse of dashboard/retain and radar/BLE/cache instances; new trip/release; command to hidden paused BLE instance does not clear the source.
2. BLE enabled before and after the check. Over 3.5 seconds, packets grew 265 → 284, array contains 16 devices and does not exceed the limit.
3. Navigating to an ancestor produces `composition_cycle`, preserved selection, and `pageInstance=0`.
4. Full preview creates new instances, boot_id and saved revision do not change. `bindingErrors=0`, `queueDropped=0`, `rejectedEvents=0`.

The fifth stage — confirmed real NTP and advancing seconds — failed with an error after 45 seconds of waiting. Therefore, the overall run has **exit 1**, not a full acceptance status. Report: `local/composition-hardware.json`; log: `local/composition-final-hardware.log`. After the check, the test diagnostic message was shortened to clock/network so that repeating it does not print the entire BLE array; `node --check` passed.

Then the saved project was read out: the original five screen packets are byte-for-byte equivalent to the backup after encoding; six shared styles match. Saved revision remains `6c619acc862edd0e`. The show command returned the saved shell without preview, with Bluetooth selected in it. Final state: `local/composition-final-state.json`. Named network/BLE/clock sources are in known; for the clock, this is the known `syncing` state, while the time itself is still absent.

Physical LCD was checked with a USB camera: top IP/NTP row, BLE contents, and selected bottom button are visible in `local/composition-final-lcd.jpg`. Helper `capture_lcd_focused.ps1 -Focus 102` confirmed restoration of original exposure and focus. Navigation events were injected via the diagnostic API into real LVGL handlers; physical finger touch was not tested.

Temporary browser testbed 5300 was stopped; main editor `http://127.0.0.1:5298/` responds HTTP 200. Embedded MCU page serves final `index-3Te0Xb2T.js` and `index-CIBYD-og.css`. No new commit/push was performed in this phase.

## Additional NTP Check

An independent UDP check separated request format from network reachability. Final verification from the controller itself is described in the [time synchronization report](REVIEW_20261023-3_network_ntp-time-sync.md).

## Pre-Commit Verification

At the owner's request, bindings, events, and composition changes along with documentation were prepared for a single commit. Re-ran and passed 280/280 JS tests, 6/6 MCP tests, full native suite, editor production build, `contract:check`, and `git diff --check`. Logs: `local/commit-js.log`, `local/commit-mcp.log`, `local/commit-native.log`, `local/commit-frontend-build.log`, `local/commit-contract-check.log`.

No re-flashing, hardware, or NTP network checks were performed while preparing the commit. The latest NTP result with Yandex and stopping diagnostics are described in a [separate report](REVIEW_20261023-3_network_ntp-time-sync.md); this item is not considered successfully accepted.
