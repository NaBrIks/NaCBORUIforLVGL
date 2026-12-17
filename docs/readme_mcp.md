# Direct API and optional MCP

[Русский](readme_mcp.ru.md)

Designer's primary path is the device's Direct API. Shared JS codecs run inside the app, and networking runs through its `HttpClient`. Node.js is not needed on a phone. Details: [connection modes and USB](https://github.com/NaBrIks/NaCBORUIDesigner#target-connection-modes).

The two MCP profiles reuse the same SPLA HTTP client: the target program's embedded endpoint and an explicitly configured external compatible endpoint. Choosing a profile does not launch a server, open an extra listener, or enable automatic fallback. Removed JS/MCP SDK servers are not restored.

## Embedded Windows proof of concept

Windows CMake `LVGL_CBOR_NATIVE_MCP=ON` enables `/mcp` inside the existing NaWServer of the demo itself. Off by default: the build excludes MCP/JSON sources, parser workspace, and the MCP PNG adapter. The normal HTTP/CBOR API remains.

The PoC exposes 12 tools for real capabilities, data catalog, project state, actions/events, and live frame capture. The JSON authoring compiler is not included in the native PoC: use Designer's direct mode for layout authoring. The catalog does not advertise missing features.

[Windows PoC build, limits, and results](readme_windows_native_mcp.md). For S3 firmware, connection uses the direct HTTP/CBOR API.

## External Designer MCP on Windows

An optional local endpoint is served inside Designer on NaWServer. It opens when `NACBORUI_DESIGNER_MCP_PORT` is explicitly set and a Direct API connection is active. An external agent accesses the selected device's tools through the same layer used by Designer chat.

`get_authoring_instructions` returns the complete English instruction bundle. `get_display_frame` returns a completed preview frame with scene metadata. [Launch](https://github.com/NaBrIks/NaCBORUIDesigner#optional-loopback-mcp-for-external-agents-windows) · [capture after navigation](https://github.com/NaBrIks/NaCBORUIDesigner).

## Ownership

`ProjectService`/`DataRegistry`/`StyleService` and LVGL execute the same data regardless of transport. Saving and preview remain separate. Local tools fetch available sources/actions/widgets from the device rather than a list of demo assumptions. System instructions and the complete JSON method reference belong to Designer.

Decision history: [ADR for the three network modes](adr/ADR_20261110_designer_three-connection-modes.md).
