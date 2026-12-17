# Live Pickup of External Project Changes — 2026-10-23

[Русский](REVIEW_20261023-4_network_project-live-sync.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

Subsequent acceptance on a real ESP32-S3 with firmware, WS events, local draft protection, and the return-home icon is recorded in the [hardware report](REVIEW_20261023_network_mcp-ws-hardware.md). The mention of an unreachable board below refers to the initial testbed stage.

## Implementation

After explicitly opening/saving a project from the MCU, the editor tracks revisions via events on the existing `/ws`. Periodic polling of the project was removed per owner clarification. After a successful save/reset, the HTTP adapter invokes an optional `onChanged` callback with the committed revision, and the application sends CBOR `{v:1,event:"project_changed",revision:"…"}` through the existing yaidfws queue. The browser command channel distinguishes notifications from ACK; no extra WS connections are created. The HTTP/CBOR read API and MCP tools are preserved; firmware was extended with event emission and advertising `project.events` in capabilities.

After WS reconnect, a single revision reconciliation is performed; events arriving during a read are coalesced into a follow-up reconciliation. The full document is loaded only when the revision differs and there are no local edits. The previous 5-second project polling variant was replaced; initial snapshots of its test remain below as auxiliary artifacts, while current browser WS verification is described separately.

The `project-follow.js` module owns the baseline snapshot, revisions, the local-edits flag, and protection against late responses. Automatic replacement reuses the existing suppression of auto-apply during workspace load. Page/node/style selection is preserved while the corresponding items exist. Opening a file and switching connection sessions disable following. On conflict, the local document stays in the browser; the baseline revision for saving is not silently replaced with a newer one.

## Verification

- `npm test`: 292/292 passed. New checks cover changed/unchanged revisions, no read before explicit binding, conflict and discarding edits, edit during read, reset during read, edits during save, selection preservation, and no POST/auto-preview on external update. Additionally: a WS event does not swallow the ACK of an active command, INFO/capabilities heartbeat does not poll the project, reconnect reconciles revision, and an event during a read is not lost.
- `npm run build`: passed, 172 modules.
- S3 build via PlatformIO `s3`: passed, image 2,205,596 bytes; editor assets repacked. This is a build, not flashing the board. Pre-existing deprecated `shared_ptr` `atomic_load`/`atomic_store` warnings remain.
- The real `192.0.2.1` board was unreachable during this check: MCP `read_project` returned `fetch failed`; the browser showed HTTP offline. Hardware acceptance of this feature was not confirmed. Nothing was written to the board; firmware, radio, and NTP were not changed.
- For browser testing, a temporary local RAM testbed was launched on `127.0.0.1:5299` with existing CBOR codecs and ProjectService API shape. It is explicitly labeled `LOCAL TEST FIXTURE`, uses previously read MCP documents/catalog, and does not contact the board.
- Chrome, isolated editor `localhost:5298`: opened the testbed project; selected `dashboard`; via real stdio MCP ran `read_project`/`save_project` against the testbed. Revision fixture-1 → fixture-2: title `LIVE / MCP UPDATE` and size 800×400 appeared automatically. The selected `dashboard` was preserved; no reload or reopening occurred. Screenshot: `local/editor-follow-live.png`.
- Then entered the local name `"Локальные правки · не затирать"` ("Local edits · do not overwrite"), saved fixture-3 via MCP with a different title and height 398. The editor showed a conflict while preserving the local name and previous document. Screenshot: `local/editor-follow-conflict.png`. MCP logs: `local/editor-follow-fixture-mcp-v2.json`, `local/editor-follow-fixture-mcp-v3.json`.
- After testing, the original project from the earlier MCP snapshot and address `192.0.2.1` were restored in the isolated tab. The temporary testbed was stopped. The owner's tab `127.0.0.1:5298` was not used.
- Current WS verification: the testbed supports upgrading the existing `/ws`, `WS online` confirmed in Chrome. After `save_project` via real stdio MCP, the testbed sent `project_changed`, and the open `dashboard` received `LIVE / WS EVENT` and 800×400 without reopening or reloading. Artifacts: `local/editor-ws-mcp.json`, `local/editor-ws-live.png`. C++ firmware passed build; hardware event delivery is not yet verified due to board unavailability.
- Conflict was also verified over WS: local name `"Локальная правка · WS"` ("Local edit · WS") was preserved after the next event; a warning was shown, screenshot `local/editor-ws-conflict.png`. After testing, the original project and connection address were restored, and the WS testbed was stopped.

## MCP Sufficiency

For reading, compiling, saving with revision, displaying, and navigating, existing tools are sufficient. Browser synchronization does not require a separate MCP channel: the source of truth is the ProjectService revision, and notifications arrive over the already open WS. For further diagnostics, an LCD screenshot and actual LVGL object bounds/scroll state would be useful. Such tools do not currently exist; they were not implemented in this work. Partial patches and a separate storage mechanism for synchronization are not needed.
