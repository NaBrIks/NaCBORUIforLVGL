# Windows: NaWServer and Web Editor

[Русский](readme_windows_api.ru.md)
The Windows application uses NaWServer for HTTP and WebSocket,
serves the built web editor, and provides shared HTTP/WS APIs.
The player's built-in MCP is described in [Connecting an MCP Client](#connecting-an-mcp-client).

End-to-end tests run against the real native server, LVGL, and persistent store;
their results are separate from board testing.

## Launch

```powershell
npm run build
node examples/windows_player/run.mjs examples/windows_player/registry-demo.json `
  --schemes examples/windows_player/registry-schemes.json --api `
  --api-store '<existing-data-directory>/windows-project'
```

`--api` opens `http://127.0.0.1:5300` with the editor at the root. The regular
`npm run player` command also enables NaWServer. Running `run.mjs` directly without API flags
keeps network access disabled.
Another port is specified explicitly with `--api-port PORT`; an occupied port is not freed
by stopping another program. Port `443` is forbidden. `--api-port 0` is used in
automated tests for an ephemeral port; the actual URL arrives in the stdout event
`{"event":"api_ready","url":"http://127.0.0.1:..."}`.

`--api-store` also enables the API if its port has not been set yet. It is a prefix for
change files, not the name of the source JSON. The launcher creates the
parent directory; it must be writable. Without an explicit prefix, the
application data directory for the opened project path is used. `--no-settings` disables
only saving the selected palette; project saving is controlled separately.
The built editor is taken from `frontend/dist`; a different directory is set via
`--web-root PATH`. The launcher passes `--api-port` and
`--web-root` to the native process; requests are served by NaWServer inside the Windows application.

The `registry-demo.json` chart requires a build with DataHistory. Appearance can be
composed from supported components/resources and arbitrary custom
`project.styles`. [Three examples and style stack](readme_appearance.md) use
the same runtime. Application palettes and the project document have separate
scopes; editing a project does not silently register a new
Appearance menu entry.

## What Sits at Each Layer

```text
Web editor / ProjectClient / DataClient
                         |
              Windows NaWServer: HTTP / WS
                         |
          ProjectService / StyleService / DataRegistry
                         |
                        LVGL
```

The NaWServer adapter does not duplicate project validation, bindings, styles, navigation, or
storage. It enforces transport body/queue limits, accepts CBOR,
passes it to the shared services, and returns the result. JSON is compiled by
shared codecs on the editor side. No separate JSON engine is added in C++.
Temporary uploaded packets are deleted after the operation; `FileProjectStore`
is used for accepted persistent changes.

## HTTP/WS Endpoints

| HTTP | Purpose |
|---|---|
| `GET /`, `/editor/`, and `/assets/...` | Built web editor |
| `GET /api/info` | Windows target, boot ID, and shared ABI fingerprints |
| `GET /api/capabilities` | Actual components, resources, methods, data/action schemas, and limits |
| `GET /api/data?kind=...` | Shared C++ query of groups/sources/actions/fields/values |
| `GET /api/data` | Compatible snapshot of values and bounded receipts |
| `POST /api/data` | CBOR write/action/diagnostic LVGL event command |
| `GET /api/project?action=info` | Service state, storage, revision, and current composition |
| `GET /api/project?action=read` | Stored project CBOR and `X-Project-Revision` |
| `POST /api/project?action=begin/chunk/finish/cancel` | Bounded project upload for preview or save |
| `POST /api/project?action=show/reset` | Separate show of stored screen and reset of change layer |
| WS `/ws` | CBOR events `project_changed`, `data_catalog_changed`, `data_changed`; ACKs for commands |
| WS `/screen-ws` | ACKs for screen commands |

## Preview, Save, and Restart

HTTP preview uses the real `ProjectService::preview`; the previously
saved project remains available via HTTP read. An invalid style,
resource, or document must be rejected while preserving the working display.

HTTP save writes the project via `FileProjectStore` with the current revision.
The operation does not switch the displayed screen: you can preview A and save
variant B. HTTP show separately loads the saved screen. A stale
revision produces a conflict; the client must read the new state instead of
automatically overwriting.

After stopping the application, restarting with the same ROM project and store prefix
picks up the accepted change layer. That persists UI descriptions, not
an automatic snapshot of all live application sources/counters. On a new
connection, you must re-read the revision and current runtime IDs.

Reset removes the change layer or a selected override via the existing operation.
The displayed instance does not change until a separate show/load. The API does not rewrite the source
project JSON file; the application palette is saved by its own mechanism.

## Receipts, Limits, and Access

HTTP `202` for data means the command was accepted into a bounded queue. Shared
`DataClient` waits for a receipt with the same ID unless `wait` is disabled. A completed command,
unconfirmed send, and evicted receipt are distinguished. `POST` is not
retried automatically. A diagnostic data `event` command invokes an LVGL callback and does not prove
physical touch or mouse operation.

The transport accepts a single project upload up to 2 MiB, chunks up to 2048 bytes,
and commands up to 4096 bytes; at most four data commands wait concurrently,
and the last eight results are kept. Catalog and selective values are computed by the
shared C++ registry with response budgets and `catalogRevision`.
Description/value limits and actual native memory remain separate
constraints; HTTP response size is not equal to total RAM consumption.

NaWServer binds to `127.0.0.1`; arbitrary `Host` and foreign `Origin` headers are rejected.
Wildcard CORS and LAN exposure are not enabled. This local API has no
separate user authentication: the client operates with the permissions of the
running application. That is not grounds to expose the port via an external proxy.

The editor and API share the same origin. The CBOR `project_changed` event arrives
over `/ws`; the editor can pick up changes saved by another API client without
reloading the tab. Local unsaved editor edits remain separate
state and require conflict resolution through the existing editor mechanism.
Showing editor styles/screens goes through the shared HTTP project preview;
the legacy direct WS command receives a negative ACK
`project_preview_required`. No separate screen executor is added.

## Native API Verification

Verify against the real NaWServer/LVGL with a dedicated test store:
preview/save/show, revision conflict, data receipts, command errors, restart,
UTF-8 paths, and WebSocket events. For `/mcp`, there is a separate
[verification suite with the option enabled and disabled](readme_windows_native_mcp.md#verification).

## Connecting an MCP Client

Designer uses the device's direct HTTP/CBOR API by default. For separate verification,
you can enable `LVGL_CBOR_NATIVE_MCP=ON` and get `/mcp` on the same address.
See [build and tool catalog](readme_windows_native_mcp.md).

An external agent can also connect to [local Designer MCP](readme_mcp.md).

## Upgrading the Windows Base Project

`WindowsProjectStore` is a host wrapper around the existing `FileProjectStore`. It
stores the base's original compiled CBOR alongside `changes` under the suffix
`.base.<baseRevision>.0`/`.1`. This is recovery data on Windows disk,
not a cache of screen instances, not a new UI format, and not part of MCU firmware.

When the authored base is updated, the saved user project is reconstructed
on the previous base via `ProjectService` and saved relative to the new one by the same
`ProjectService`. The entire effective project and its revision are preserved; new base
screens are not mixed into the user's design. Reset returns the new base.
Publishing `changes` happens only after the new LVGL screen loads successfully.
The core base fingerprint check remains strict.

For an old `changes` file without a saved base, you can pass the exact previous
JSON/CBOR version once: `npm run player:graphics -- --base-recovery original.json`.
A mismatched version or different project ID returns an error, and `changes` is not erased.
After successful recovery, the next launch does not need that argument.
Do not run two players simultaneously with the same `changes` prefix. Bases
are stored by revision; old files are not automatically deleted.

Verification: `node examples/windows_player/test-base-migration.mjs PATH_TO_EXE`.
The earlier hidden harness test verifies the exact project, revision, and real styles after
base change; reset, restart, recovery JSON, and immutability of both `changes`
banks on a faulty recovery. Only temporary test stores are used.

## Real Frame in the Shared Editor

In `/editor/`, the preview panel has tabs "Layout / LVGL". The second uses
the same `NativeViewer` as the standalone `/viewer`, using the current connection address.
Switching tabs or editor pages does not switch the runtime: it displays the
current display, not necessarily the selected document. The embedded variant is
read-only; displaying a document still uses the explicit "View on MCU" button.
Protocols and the Windows CORS/Origin gate did not change.

Details and browser check command:
[editor modules](readme_modules_files_css_mcp.md),
[acceptance report](reviews/REVIEW_20261109_web_editor-native-preview.md).
