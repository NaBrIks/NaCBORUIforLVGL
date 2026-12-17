# ADR: Unified NaWServer API for Windows and MCU

[Русский](ADR_20261107_network_nawserver-http-api.ru.md)
Status: accepted by direct owner instruction on 2026-11-07.

All application HTTP/WS and end-to-end network tests use `NaWServer` on every
platform. The Windows player links against its standard Windows backend. The
built shared web editor is served by the same server from a single origin.

The existing `ProjectClient`/`DataClient` and stdio MCP use `/api/info`,
`/api/capabilities`, `/api/data`, and `/api/project`. `/ws` carries CBOR events
for project, catalog, and data updates. `NaWServer` handles TCP/HTTP/WebSocket
and network management; `ProjectService`/`DataRegistry`/`StyleService` retain
application logic.

Short callbacks are serialized with LVGL work via `lv_lock`. Data `POST` returns
`202` and enters a bounded queue executed by the application. `ProjectService`
separates preview/save/show and checks `revision`; `FileProjectStore` retains
two change generations. Server shutdown precedes application destruction and is
never performed under the GUI lock. Arbitrary deferred HTTP is not introduced.

The frontend compiler, shared JSON/CBOR codecs, and stdio MCP remain host tools.
They do not create product or test network listeners. Unit tests use an
in-memory transport; network end-to-end checks use real `NaWServer`.

By default, Windows listens on `127.0.0.1:5300`; port `443` is prohibited. The
persistent store and its existing UTF-8 paths are preserved. There is no
automatic data migration: the same prefix as the original project is used.

Guide: [Windows API](../readme_windows_api.md).
