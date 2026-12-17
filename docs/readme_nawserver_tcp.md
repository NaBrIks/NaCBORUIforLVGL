# Building on the shared NaWServer TCP stack

[Русский](readme_nawserver_tcp.ru.md)

Update 2026-10-28. The S3 example uses `NaWServer::HttpServer`, `TcpHttpBackend`, and `tcp::IdfTransport`. The older `<NaWServer/server.h>` / `Server` was a native HTTPD compatibility wrapper and is no longer used.

- Selection of `CONFIG_NAWSERVER_BACKEND_TCP=y` and WebSocket is pinned in defaults.
- The HTTP worker uses a 12 KiB stack (`CONFIG_NAWSERVER_TCP_HTTP_STACK_SIZE=12288`): rich UI catalog handlers need more than the minimal server profile.
- The build script reconciles these parameters into previously created `sdkconfig` files without overwriting other local board and storage settings.
- Transport starts after the application initializes the network subsystem. Startup errors are checked via `tcp::Status` and `HttpError`.
- HTTP `/api/info`, `/api/capabilities`, `/api/project`, `/api/data` and WS `/ws`, `/screen-ws`, `/component-ws` are preserved; JSON/CBOR schemas and ABI did not change.
- ROM gzip assets are sent via `sendImmutable`: their memory is static and outlives the backend. Dynamic JSON snapshots use ordinary send; they must not be marked permanently immutable.
- Application limits: 12 TCP connections, HTTP headers up to 4096 B, HTTP body up to 4096 B. WS uses bounded library settings. Application host/port are preserved. Admission/QoS, API-reserve, and SSE are not enabled without application demand.

Build: `npm run build`, `node tools/pack_assets.mjs`, `./tools/build_s3.ps1`. SDK is the previously chosen shared ESP-IDF 5.5.6 profile; upgrading to IDF 6.x is not required for the shared TCP stack. SDK details: [shared environment](readme_shared_idf.md).

This used the active `NaWServer` working copy on top of `632dafd` with local adjustments. Exact state and raw logs are saved locally; verification does not imply those uncommitted adjustments exist in the remote repository. The sibling library is not modified in this task.

Checks: 298 JS tests, 8 MCP, `contract:check`, and production build — PASS. Full S3 flash and hardware acceptance of HTTP/WS, MCP, bindings, nested navigation, and embedded editor completed. [Conditions and results](reviews/REVIEW_20261028_network_tcp-hardware.md).

Full S3 build: PASS. ELF contains `HttpServer::begin`, `TcpHttpBackend::start`, and `tcp::IdfTransport::start`; `EspIdfHttpBackend::startNative` is absent. CMake early selection and final `sdkconfig` confirm TCP. Linker: 84436 B static RAM, 1945345 B Flash; this is not a measurement of free runtime RAM. `sdkconfig` migration and idempotence check: PASS.

Rebuild against an existing profile via the updated script: PASS.

## Flashing and startup page

`tools/project_image.mjs` without an input JSON builds a demo project with startup page `shell`: standard top status bar, center container, and bottom buttons. Explicit `--project-json` preserves the author's chosen startup page. Adding a shell does not alter the sizes of its child pages: overflowing the area shows up in preview and causes container scrolling.

```powershell
./tools/build_s3.ps1
./tools/build_project_fs.ps1
./tools/deploy_s3.ps1 -Port '<serial-port>' -ExpectedMac '<device-mac>' -FullImage
```

`-FullImage` writes bootloader, partition table, application, and SPIFFS; it checks chip/MAC, preservation of NVS/PHY/factory partitions, Flash size, and hashes of all four written regions. That command replaces the project SPIFFS. Running without the flag remains an app-only update.

Hardware verification on this bench runs through the board's HTTP/WS APIs. [Player embedded MCP](readme_windows_native_mcp.md) is verified separately on Windows.

## API update 2026-11-07

Current `NaWServer` selects handlers via declarative `RouteDescriptor` through `HandlerBase::routes() const`; `canHandle` has been removed. `DataApi`/`ProjectApi` adapters and the embedded assets table were migrated to this interface. URLs and application JSON/CBOR protocols remain unchanged. Old `CONFIG_NAWSERVER_BACKEND_TCP/HTTPD` options are no longer set; WebSocket and stack size remain explicit settings. Actual acceptance and verification bounds are in [the report](reviews/REVIEW_20261107_network_web-stack-s3.md).
