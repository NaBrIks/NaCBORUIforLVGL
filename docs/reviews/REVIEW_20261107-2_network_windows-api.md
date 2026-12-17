# Acceptance: NaWServer, Windows LVGL, Web Editor, and MCP

[Русский](REVIEW_20261107-2_network_windows-api.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


Date: 2026-11-07. Network layer — standard NaWServer Windows backend. Shared C++ `ProjectService`/`DataRegistry`/`StyleService` execute projects and events. Persistent storage uses existing `FileProjectStore` and UTF-8 paths.

## Verification Result

- Release Windows builds with and without history succeeded. Real NaWServer serves `frontend/dist`, API, and WebSocket from a single loopback origin.
- `test-api`: PASS, 7.34 s. Verified real HTTP/WS/MCP: Host/Origin, Content-Type and body limits, negative WS responses with string IDs and explicit rejection on backpressure, `project_changed`/`data_changed`/`data_catalog_changed` events, preview/save/show/reset, revision conflict, style persistence after restart, Unicode directories, and rejection on corrupted CBOR.
- `test-catalog`: ON PASS, 3.67 s; history OFF PASS, 1.99 s. In OFF, there is no sampler allocation and no history sources. Reverse events remain available.
- JavaScript: 326/326; MCP unit: 9/9; `contract:check` and full native suite PASS. Separate S3 build PASS; no upload to board was performed.
- Isolated headless Chrome loaded the real editor, automatically connected to the same-origin API; HTTP and WS online. A change through real stdio MCP appeared in the editor without reload. With a local edit, an external change created a conflict while preserving the local draft. The original project was restored through MCP with revision control.
- Project messages are presented as a compact status and an on-demand dialog. Top coordinate of the document remained 334.125 px before/after update, on conflict, and when opening/closing details; scroll did not change. Closing the dialog returns focus to the status button.

Browser checks and native tests did not use the owner's mouse/keyboard. Private paths, snapshots, and measurements were left in ignored `local`. User saved project and its scheme were preserved; gallery has a separate project key.

## Boundaries

HTTP callbacks are serialized with LVGL via `lv_lock`. Responses own their bytes; static files are streamed. Data commands and receipts are bounded by queues. Managed WS arena accounts for RX/TX and overhead memory; when ACK cannot be sent, the connection is explicitly closed without losing confirmation during an ongoing session. Network tests use the same NaWServer; there is no separate test HTTP server.

Architecture model updated via SeMaps MCP. Owner instruction on the unified stack is recorded in `AGENTS.md`. Board and NTP were not modified in this work.

Graphics acceptance is described in the [guide](../readme_graphics.md): real decoders, animated GIF, SVG/Bezier, polyline, and Canvas are verified by a separate hidden Windows test rather than browser emulation.

Final graphics profile ON and separate lean OFF were built. On ON passed `test-graphics` (18 samples, BIN=RAW, GIF during data pause, four schemes, transitions across five tabs), `test-resize`, and `test-system`. On lean OFF passed full `test-window`; extended graphics are not required by ordinary widgets, bindings, events, or nested pages.

Final TX2 acceptance: 12 ordinary negative ACKs with exact IDs; a separate burst of 16 requests produced an observable disconnect, then reconnect and all required WS events passed. The test has no silent waiting on a closed connection. The running copy matches the verified EXE. On it, gallery is open, MCP `read_project` returns `graphics-gallery`, `bindingErrors=0`. Built browser editor is connected: HTTP/WS online.
