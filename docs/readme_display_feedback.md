# Real LVGL Frame and MCP Boundary

[Русский](readme_display_feedback.ru.md)
The Windows target provides `/api/view/frame` via the existing `NaWServer`.
The web editor and `NativeViewer` read BMP directly from the target; this is an LVGL frame,
not a desktop screenshot or a browser re-render of JSON. Fetching a frame does not
save the project and does not switch the page.

## Snapshot in MCP

In Designer with direct connection, `get_display_frame` uses the last
completed preview frame and encodes it to PNG on the PC.
`fresh:true` waits for the next completed update, `afterScene` waits for a frame
after a scene change. When preview is absent, a frame is requested
from the device. Designer's external local endpoint on Windows uses the same
path. See [snapshot via Designer MCP](https://github.com/NaBrIks/NaCBORUIDesigner).

The optional [Windows player MCP](readme_windows_native_mcp.md)
captures the LVGL frame and encodes PNG inside the player.

## LVF2 Chunks on S3

The device advertises `native_view_packet_version: 2` in `/api/info`.
Designer and `NativeViewer` request `GET /api/view/frame?packets=2&since=<revision>`.
An empty 204 response means there are no new regions. A full frame is needed on the first
request, scene change, or history loss. Legacy BMP and LVF1 remain available.

In `DIRECT` mode, history is collected from LVGL flush rectangles. Distant regions
are transmitted as separate chunks. Two regions are merged only if the
bounding rectangle is no more expensive in pixels than the original two. History size
is capped at 192 rectangles, with up to 12 regions in a response plan. In `FULL` mode, LVGL
reports full-screen redraw, so every changed frame remains full.
In `DIRECT` mode, buffers are still full-sized. LVGL updates only the needed areas,
while the RGB controller continues scanning out the whole screen. `DIRECT` is the mode of the new
S3 configuration; a saved device choice takes precedence.

In the "Device -> Display" section, there are RLE and "Chunk buffer". The same is set
by the `rle` and `rleBuffer` fields in a CBOR `POST /api/display/config` request.
Settings take effect after restart. With RLE and the buffer enabled, the encoder
uses 4 KiB, compares sizes for each chunk, and picks RAW if
RLE does not shrink the data. With the buffer disabled, RLE writes into `NaWServer`'s network
buffer and can sometimes increase size. When RLE is off, no chunk buffer
is allocated. Working framebuffers are used, without a full-screen copy.

Both chunk kinds have a 32-byte little-endian header. The first 4 bytes are
`LVF2`, then three `u32` — payload size, revision, scene, then `u16` —
x, y, width, height, display width and height, format (`1` = RGB565LE), flags.
Bit 0 marks the last chunk, bit 1 marks RLE. RAW has exact payload size.
RLE uses size `0` and is read until the specified rectangle is filled
(up to 4096 unpacked bytes). The low 7 bits of a token specify pixel count minus
one. The high bit means repeating the next RGB565 word. When zero, the token is followed
by literal RGB565 words. The entire HTTP stream ends at EOF, and the last-chunk flag
allows the client to distinguish a completed update from a truncation/drop.
`X-Frame-Raw-Bytes` specifies the unpacked byte volume for progress.

## HTTP and WebSocket in Designer

S3 advertises `native_view_ws: true`. In Designer's preview, you can toggle
HTTP / WS. HTTP uses the existing streaming GET. WS holds a connection to
`/api/view/ws`. Designer sends the last applied revision as a decimal
number, then waits for a change. One request is active at a time. The server sends
`begin,revision,scene,x,y,width,height,cropWidth,cropHeight,rawBytes,full`,
then binary fragments of the same LVF2 chunks, and text `end`.
`idle` ends waiting with no changes. On scene change, the server stops
producing old fragments and sends `cancel`. The client rolls back the incomplete
update and requests a full frame. Until new chunks arrive, the last completely
received frame remains on the canvas. Bytes already passed to transport may
arrive before `cancel`.

One WS client is supported. On S3, it has one managed 4 KiB network block available.
A binary fragment fits up to 4092 bytes of LVF2, including multiple compressed
chunks. The application keeps one prepared fragment until the network block
is freed. HTTP and WS share the common source, RLE encoder,
and the limit of one active frame transfer. Input presses continue through the existing API.

Next to `Progressive`, one line always displays the total update volume,
processed volume, and progress bar. For LVF2 these are unpacked bytes. 800×480 RGB565
takes 768,000 unpacked bytes. In `DIRECT` mode, when transferring only a clock or
other zones, the total volume equals the sum of their sizes. Actual network volume
with RLE is smaller and becomes known by the end of the transfer.

## Microcontroller

Windows BMP is not a mandatory MCU format. Explicitly declare
width, height, stride, format and byte/bit order, owned lifetime,
bytes/pixels limits, and capture support. Do not guess the format from CPU name
or return another target's frame when the selected device is unavailable.
With partial draw buffers, a full frame may require extra memory
and redraw; this must be verified on the specific board.

[Native view](readme_modules_files_css_mcp.md) ·
[Designer](https://github.com/NaBrIks/NaCBORUIDesigner) · [MCP Status](readme_mcp.md).
