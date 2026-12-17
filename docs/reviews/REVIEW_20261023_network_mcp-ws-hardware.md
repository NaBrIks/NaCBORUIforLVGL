# ESP32-S3: MCP → WS → Browser, Conflict, and Return to Home Screen

[Русский](REVIEW_20261023_network_mcp-ws-hardware.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

Date: 2026-10-23. This is acceptance testing on a real device, complementing the [initial verification](REVIEW_20261023-4_network_project-live-sync.md).

## Device and Final Firmware

- Waveshare ESP32-S3-Touch-LCD-7 Rev1.2, COMx, MAC `02:00:00:00:00:01`. Chip/MAC verified by esptool before writing.
- Updated only the application starting at `0x10000`; the partition table was verified to match. SPIFFS, NVS, PHY, and bootloader were not written.
- Final firmware.bin: **2,206,416 bytes**, SHA-256 `2c6a0137a2148127cb74283b16f42d186865977e63de326a734b09ab2198374b`. Esptool confirmed the hash of written data.
- After boot: IP `192.0.2.1`, `boot_id: s3-8ddf5d3b`, LVGL 9.6.0. Capabilities advertise `project.events:["project_changed"]`.
- Before flashing, the project was read via real stdio MCP into `local/ws-hardware-project-backup.json`. Revision `ba3c561d966c4815` survived the app-only update.
- All eight files of the embedded site matched `frontend/dist` byte-for-byte: 600,764 source bytes, 200,733 gzip bytes. Result: `local/modules-device-assets.json`; firmware data: `local/s3-deployment.json`.

The final check below was performed in the embedded editor at **http://192.0.2.1/** in Chrome; beforehand, the same scenario was tested from the local editor. The owner's tab on `127.0.0.1:5298` was not used. Changes to the saved project were made only through the MCP tool `save_project`; the browser read the result via the existing API and received events via the existing `/ws`.

## Live Pickup Without Reload

1. Explicitly opened the project from the MCU, selected `dashboard`, and kept this editor page open.
2. Via MCP, changed the title to `WS / MCP LIVE` and the project height from 408 to 400, and saved with the original revision.
3. The MCU returned revision **`a452c0c6585e63d9`** and sent the binary CBOR event `{v:1,event:"project_changed",revision:"a452c0c6585e63d9"}`. An independent WS observer received the same revision. The MCP response was recorded at 09:45:32.264Z, the event at 09:45:32.291Z; this is observer receipt time, not a browser rendering measurement.
4. The already-open `dashboard` immediately showed the new title and **800×400**. There was no reopening of the project, switching to another page, or reloading the browser. Selection of `dashboard` was preserved.

Log: `local/ws-hardware-change.json`. Screenshot: `local/ws-hardware-browser-live.png`.

## Conflict with a Local Edit

1. In the browser, entered the local project name **"Локальная правка · проверка МК"** ("Local edit · MCU check").
2. Via MCP, saved the next external change to `dashboard`: title `WS / MCP CONFLICT`, height 398. MCU revision — **`1abf959fedbfcce3`**; WS delivered the same revision.
3. The browser displayed a conflict warning. The local name was preserved; the local version of `dashboard` remained `WS / MCP LIVE`, 800×400. The external document did not overwrite it.
4. A separate MCP save attempt with the stale revision `a452c0c6585e63d9` received **HTTP 409 `project_revision_conflict`**. Reading again confirmed that the saved revision had not changed.

Logs: `local/ws-hardware-conflict.json`, `local/ws-hardware-stale.json`. Screenshot: `local/ws-hardware-browser-conflict.png`.

## Project Restoration and Home Icon

Via MCP, the original `dashboard` was restored. The entire saved project after the test matched the backup, including the original revision **`ba3c561d966c4815`**. The test local edit was cleared by explicitly reopening the restored project. For successful save/read checks, the composition state was compared before and after: saving did not switch the LCD.

To test returning, an unsaved shell variant with initial page `radar` was shown via MCP. A direct root preview of the 800×408 child page does not match the 800×480 physical display (`display_size_mismatch`), so the child screen was tested inside the shell. The saved project was not modified during preview.

In the embedded site, while staying in the editor on another page, clicked the highlighted home SVG icon in the top bar. The button read the MCU's saved entry and showed **shell**, `preview:false`, with **dashboard** selected. It did not switch the browser page or replace its local document. Additionally verified the case where the local entry `"Экран 1"` ("Screen 1") differs from the saved entry `shell`: the saved entry was used. The button tooltip reported the result `"Saved screen shell shown"` (`"Показан сохранённый экран shell"`).

Screenshot: `local/ws-hardware-home-button.png`. Logs: `local/ws-hardware-preview.json`, `local/ws-hardware-restore.json`, `local/ws-hardware-final.json`. Final composition: root instance 8, child instance 9, shell/dashboard, no load error.

## Diagnostics and Build Checks

- Across the change/conflict/restore/final stages, `boot_id` remained `s3-8ddf5d3b`; no reboots occurred during the final scenario.
- `bindingErrors: 0`, `lastError` is empty. BLE continued scanning: packets 1340 → 1474 → 1611 → 1759, array contains 16 devices, dropped 0. No radio stop/clear commands were issued.
- `npm test`: **293/293**; MCP stdio/API: **8/8**; `npm run contract:check`: passed. Editor production build: 176 modules; S3 build: passed.
- NTP code, server list, timezone, sdkconfig, and firewall were not changed. Only per an additional question from the owner was the source state read: `syncState:"syncing"`, confirmed time not yet available. The existing configuration contains three servers: `ntp1.yandex.ru`, `pool.ntp.org`, `time.google.com`.

Screenshots and detailed JSON logs are stored in ignored `local/`; they are not included in the initial commit. This check confirms the protocol, browser UI, and ProjectService state. A camera photo of the physical LCD was not taken in this acceptance check.
