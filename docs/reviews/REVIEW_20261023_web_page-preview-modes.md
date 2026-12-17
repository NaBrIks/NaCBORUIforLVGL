# Passive Page Selection and Two Preview Modes

[Русский](REVIEW_20261023_web_page-preview-modes.ru.md)

Date: 2026-10-23. Owner requirement: selecting a page does not switch the LCD, auto-apply triggers after edits; standalone display and display inside a real container are available explicitly.

## Implementation

- The controller compares document snapshots together with the page ID. A different selected page is not treated as an edit. When leaving a page, changing mode, performing an external read, or toggling auto-apply, the queue is cancelled, including before executing a deferred microtask. An already sent operation completes normally.
- `modules/composition/page-preview.js` uses the existing `projectCompositionGraph`; there is no separate page graph/view or new MCU API. Insertion target selection is shared between the browser and the hardware button. Actual paths are bounded to 32 variants and the current depth limit.
- For container preview, the temporary copy receives the required `view.initial` values along the path. Original sizes, policies, bindings, and events are preserved. Component selection in the browser refers to the instance of the edited page, even when parents and children share identical local IDs.
- For standalone preview of a smaller page, a temporary root LCD page is used with a normal `view`, `sizing: design`, and scrolling. This is the same composition and the same `ProjectClient.preview`, without duplicating loading logic. The wrapper counts toward standard composition limits.
- S3 advertises the active LVGL display resolution via `capabilities.display`. With older firmware, the size of the project's entry page is used. NTP was not changed.

## Automated Checks

- `npm test`: 300/300.
- MCP: 8/8; protocol and adapter unchanged.
- `npm run contract:check`: passed; ABI unchanged.
- Production build and S3 build: passed. Pre-existing deprecated `atomic_load/store(shared_ptr)` warnings remain.
- New checks cover passive selection, real edits via editor document replacement, explicit send, external load, queue cancellation on navigation away and external replacement of the same page, paths through multiple parents, preservation of the source project, and the physical display wrapper.

## Browser and Real Board

ESP32-S3 board, COMx, MAC `02:00:00:00:00:01`, address `http://192.0.2.1`. Flashed app-only at address `0x10000`, with MAC and flash hash verification; filesystem, NVS, and partition table were not rewritten.

On test boot `boot_id: s3-75c51973`:

| Action | Verification via MCP / ProjectService |
|---|---|
| Selecting Trip → Radar and container mode with Auto enabled | Composition stayed `shell`, instance 3, child instance 4 / `dashboard`, preview false |
| Explicit "View on MCU" in container | `shell`, instance 5, child instance 6 / `radar`, preview true |
| Changing page height via keyboard in W/H field | Without a separate button press, instance 7 appeared, child instance 8 / `radar`, different preview revision |
| Explicit standalone display | `__page_preview__`, instance 9, child instance 10 / `radar`, preview true |

At every step, the saved project was read back: exact match with the backup, revision `ba3c561d966c4815`. `bindingErrors=0`. Normal switching was verified by comparing the entire display structure and boot ID, not just the page name.

In the browser, the statusbar and bottom tabs are visible in container mode; W/H apply to the edited Radar page, while the canvas label applies to the outer screen. Clicking `POLAR / SURROUND VIEW` selects `title` on the nested page. Hardware display was confirmed by camera. Exposure and focus were restored after shooting.

Local evidence (not included in Git): `local/page-preview-hardware-{start,passive,container,edit,standalone}.json`, `local/page-preview-container.png`, `local/page-preview-lcd-{container,standalone}.jpg`. During testing it was necessary to wait for HTTP preview completion before reading status: a snapshot taken mid-transfer naturally reflects the previous composition and is not counted as the send result.

The final draft of the test tab was re-read from the MCU. The user's draft on another origin was not modified. The saved project was not written. Final upload of current embedded assets and verification afterward are recorded below.

## Final Firmware and State

- Application: 2,208,192 B, SHA256 `b0e7a2660cd47f76138d37f845b2dbe5d02ceeabe84dc1dadd697888bfba96cf`; flash hash verified.
- After boot: `boot_id=s3-56096ceb`, IP `192.0.2.1`, `capabilities.display=800×480`.
- Via MCP, confirmed the original full project and revision `ba3c561d966c4815`; LCD is back on the saved `shell` with `dashboard`, preview false; `bindingErrors=0`.
- `check_embedded_assets.mjs`: all 8 files match the final `frontend/dist` (604,343 B source assets, 202,180 B flash assets).
- Evidence: `local/page-preview-hardware-final.json`, `local/s3-deployment.json`, `local/modules-device-assets.json`.
