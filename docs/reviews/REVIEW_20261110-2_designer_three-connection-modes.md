# Designer: Three Connection Modes and Endpoint Catalog — 2026-11-10

[Русский](REVIEW_20261110-2_designer_three-connection-modes.ru.md)

## Implemented

The primary Direct API mode uses the existing JS codecs inside BlazorWebView. Network requests are made by the application's restricted same-origin `HttpClient`. There is no Node runtime, MCP SDK server, separate listener, or intermediary process. SPLA still owns the model, history, queue, and `IToolHost`.

Native MCP and MCP proxy are two independent URL profiles for the same SPLA HTTP client. No external server is installed/started. Native Windows MCP is an optional PoC on NaWServer (`LVGL_CBOR_NATIVE_MCP`, OFF by default) with 11 real tools; JSON-authoring operations remain in Direct API and are not advertised in the native PoC.

Settings gained a catalog of named endpoints with stable IDs, separate modes/addresses, adding, copying, and deleting. Legacy settings migrate into the first entry. Model/provider are shared; the key remains in `SecureStorage`. Selecting/saving a profile is passive and requires an explicit reconnect. The active endpoint name is visible in the header. The old frame and diagnostic parameters are hidden when switching targets; copying such a frame is disabled. `Close`/`Save` buttons are always visible, fields scroll inside the panel.

## Verification

- JS suite — 366/366 PASS, including contract tests and eight Direct API tests.
- `contract:check`, frontend/codec module build — PASS; runtime module 268.71 KB (gzip 66.50 KB), with no Node/MCP SDK imports.
- Core suite — PASS: existing SPLA chat/queue/cancellation/Markdown and new direct catalog/call/image/layout-debug checks; profile migration, edit capture on selection, deep clone, and deletion without resurrection.
- Windows MAUI — builds with zero warnings/errors. Verified first build with missing generated bundle and repeat build with it present: module is included in Static Web Assets and output with no duplicates.
- `test-designer-direct.mjs` — 20 checks, 21 tools, 126 requests to a real hidden Windows LVGL/NaWServer with MCP disabled. JSON read/preview/save, nested navigation, styles, clicked/action/binding, receipts, revision conflict, and exact project after restart — PASS. Temporary stores used.
- In real MAUI/WebView: Direct API provided 21 tools and a 1024×640 PNG. Via the local JS module and C# HTTP callback, a button was created in a child page, `clicked` changed the source/binding to 1, and saving was confirmed by re-reading. The actual frame shows the button, counter, standard status bar, and bottom navigation. This check was also run on an isolated MCP-OFF demo.
- Layout diagnostics confirmed through UI; original state restored.
- Native MCP PoC: SPLA and open MAUI discovered 11 tools and received an actual 512×320 PNG. ON/OFF native E2E and Origin checks passed.
- Proxy profile: unreachable address gave an error without fallback. Then the profile connected to a compatible native MCP endpoint. No separate external proxy service was deployed; client mode/routing was verified.
- Catalog through UI: single-entry migration, renaming, copying with another mode, adding, deleting with save, canceling deletion — PASS. Three entries and the selected endpoint persisted across restart. The last entry cannot be deleted.
- Visually checked EN/RU, table, labels, and footer visibility without overflow. The working Windows project and its revision matched before/after verification. Left on Direct API with Windows selected; the app is connected and showing a real frame.

## Fixes During Verification

Passing `X-Project-Revision` through the C# callback is mandatory for the shared `ProjectClient`. Redirects are forbidden, responses/requests are bounded, and cookies and model key are not forwarded to the device. Scope cancellation and call ID stop JS/native HTTP, not just JSInterop waiting. ACK of an already executed save is preserved on disconnect; unknown outcome of a cancelled mutation is explicitly marked `unconfirmed`. `layout-debug` discovery and queue use the shared active tool host rather than only an MCP session.

## Boundaries

Windows was verified. Android UI/codecs are shared, but new phone acceptance is not claimed here. S3 was not flashed or used for network verification in this iteration; an endpoint entry in the local catalog does not constitute connecting to the board. External LLM providers were not called by this acceptance. Native MCP PoC has its own cost: comparable Release EXEs ON/OFF differed by 223744 bytes; this is not an MCU Flash/RAM measurement. See `readme_windows_native_mcp.md`.

Measurements/screenshots are only in ignored `local/`. Actual endpoint addresses, keys, and user projects are not included in the public report.

### Addendum: Connection Catalog

Following owner clarification, the catalog was moved to the top of Settings. Verified three named entries with different modes, saving/deleting a copy, canceling deletion, and restoring all entries/selection after MAUI restart. When switching targets before reconnecting, the old frame is genuinely absent from the UI and the previous endpoint name is not shown as the new active connection. Model and key remained shared. `Close`/`Save` footer is visible without scrolling; fields scroll in their own region. Final build — 0 warnings/errors; shared JS suite 366/366, Core suite PASS.

### Addendum: Separate Model / Devices Tabs

Windows MAUI built with zero warnings and errors. Through a real WebView, two tabs and independent drafts were tested: saving `Devices` does not destroy an unsaved model. Saving the model does not clear pending `Reconnect` after switching devices. Before explicit `Connect`, the old frame is absent and copying is blocked. Finally restored Windows Direct API, displayed a real frame; chat and queue are empty. Key was not extracted to logs. `Retry-After` forwarding through the native HTTP bridge was verified by presence in the allowlist. Shared JS suite updated: 372/372 PASS.

Additional hardware work per a new owner request is described separately: [S3 diagnostics](REVIEW_20261110_examples_s3-layout-diagnostics.md). It does not belong to the previously passed Windows acceptance; its incompleteness is explicitly noted.

### Addendum After S3 Flash

Following a new owner request, diagnostics were actually verified on S3 and from MAUI, including RGB565→PNG and all global parameters. Separate settings tabs and the selected S3 profile persisted across restart. Hardware verification details and fixes: [S3 report](REVIEW_20261110_examples_s3-layout-diagnostics.md).
