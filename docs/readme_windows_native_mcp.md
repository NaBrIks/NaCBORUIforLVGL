# Windows: Optional Native MCP PoC

[Русский](readme_windows_native_mcp.ru.md)
The primary Designer path is the device's direct HTTP API with shared JS codecs in
MAUI/WebView. It does not require an MCP endpoint, a Node process, or a proxy.
This separate experiment evaluates the cost of a real built-in MCP.

## Build

`LVGL_CBOR_NATIVE_MCP` is **OFF** by default. A normal Windows build contains no
NaWServer MCP/JSON sources, parser arena, tool registry, or MCP PNG adapter.
Existing HTTP/CBOR APIs, WebSocket, and LVGL BMP viewing remain unchanged.

For the experiment, add this during Windows CMake configuration:

```powershell
cmake -S examples/windows_player -B local/windows-mcp-on -DLVGL_CBOR_NATIVE_MCP=ON
cmake --build local/windows-mcp-on --config Release --target nacborui_player
```

LVGL/TinyCBOR/NaWServer paths are passed with the same parameters as for the normal
player. `/mcp` appears on the **same address and port** as the HTTP API,
not in a separate process/listener. For verification, launch an explicit test project
and separate store. Do not replace the owner's current project.

## Implemented Boundary

NaWServer owns HTTP and MCP JSON-RPC/Streamable HTTP. The callback operates on the same
`Application`, `ProjectService`, and `DataRegistry` under the existing LVGL lock;
there are no HTTP self-requests, SDK bridge, or separate engine.

12 real tools are available: `get_device`, `get_ui_reference`,
`get_project_status`, `get_data_catalog`, `get_data`, `get_display_frame`,
`show_project_screen`, `refresh_project_display`, `invoke_action`,
`write_source`, `send_event`, `send_view_input`. Six tools read data. The rest perform
explicit actions of the existing services. For child screen events, `instance`
from the current composition status is required.

**JSON markup is not compiled in this endpoint.** Read/write tools for editable
Project/screen/style JSON, `preview_project`, and `save_project` are not declared.
Full authoring by description remains in Designer's Direct API mode.
Do not present this PoC as a complete alternative builder.

`get_ui_reference` serves the existing English shipped guides from
`packages/authoring-prompts`, relative to the repository web-root. To run this
PoC outside the checkout, those files must also be available. Missing files or exceeding
the budget returns an error rather than a truncated guide.

## Image and Budgets

The frame is captured from real LVGL via the existing snapshot path. The already included
Windows LodePNG encodes a downscaled RGB frame into PNG; MCP uses standard
`image/png` image content. It does not require a JavaScript encoder or external process.
Size is limited to at most 512 px on the long side and 44000 bytes PNG. If
needed, the resolution is scaled down; the PNG format carries the actual W/H.
Regular `/api/view/frame` remains BMP with its own separate limit.

The PoC explicitly allocates a 65536-byte reader arena and 65535-byte output, plus registry and
service structures. JSON input is limited to 65535 bytes, depth 32, 8192 values.
The Windows managed response buffer is increased from 8192 to 65535 bytes only when ON,
because base64 PNG did not fit in 8192: the very first large image caused
`503 No client capacity`. Connection and keep-alive counts were not increased.
HTTP bodies for `/api/*` keep the previous 4096-byte limit.

This is not a complete RAM assessment. Temporary snapshot BMP/XRGB, RGB preview, and PNG/deflate
also use memory and CPU; on Windows they use host RAM. Those costs were
neither ported nor declared acceptable for an MCU.

NaWServer received a narrow extension `mcp::Tool::image_mime`: `null` preserves the
prior text callback, while MIME enables standard base64 image content.
Shared response limits/validation and the overflow mechanism remained intact. No
proprietary image containers were introduced on top of MCP.

## Verification

```powershell
node examples/windows_player/test-native-mcp.mjs PATH_TO_ON_EXE
node examples/windows_player/test-native-mcp.mjs PATH_TO_OFF_EXE --disabled
```

The ON test checks initialize/negotiation, absence of unimplemented JSON tools,
real status/reference/catalog and PNG, a large image on the first tool call,
then repeated large/small replies and project immutability. The OFF test checks
absence of MCP and a working direct API. The tests spawn hidden instances, use temporary
stores, and do not touch the owner's mouse or keyboard.

The separate NaWServer test `mcp_image_test` checks compatibility of previous text,
image content, and an explicit bounded error instead of a truncated large response.
S3, its firmware, Setup, and NTP were not changed by this experiment.

A Release ON/OFF comparison on the same source/dependency revision produced EXE sizes of
2521088 / 2297344 bytes, a difference of 223744 bytes. That is the Windows executable size,
not an MCU Flash measurement or a general benchmark. The OFF build project was additionally
verified: JSON/MCP sources and `native_mcp.cpp` are absent from the compile inventory.
OFF passed the existing native frame/pointer/bindings verification.

`send_view_input {x,y,pressed}` passes the pointer to the standard LVGL indev: coordinates of the source display, including release after a gesture. This is the same `Pointer` and 500 ms watchdog used by direct `/api/view/input` with CBOR.
