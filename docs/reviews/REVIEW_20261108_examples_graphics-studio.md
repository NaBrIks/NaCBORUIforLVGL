# Acceptance of Two Windows Demos, Graphics, and Assistant

[Русский](REVIEW_20261108_examples_graphics-studio.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


Date: 2026-11-08. Both profiles use the same C++ runtime and NaWServer. Boards, NTP, and unrelated processes were not modified. Commit/publication were not performed.

- System: authored topology 32/2 removed. Real dimensions are obtained from `DataRegistry`/DXGI/PDH; unavailable counters remain gaps. Verified matching of the actually detected topology without pinning hardware models in public project sources.
- Graphics: independent profile without `SystemMetrics`. Five pages: raster, vector, remote, empty MCP canvas, settings. All 19 samples share a single checkerboard backdrop. BIN/RAW: 0 differences; GIF changes while the generator is stopped. Transparent corners of PNG/ARGB/A8 reveal the backdrop.
- Custom color SVG, four schemes, and labels were verified with real native snapshots. Decoders and Vector API are real LVGL.
- The remote is represented by JSON/CBOR data. The generic `polygon_button` knows nothing about remote directions/keys. Drawing and `ADV_HITTEST` use the same normalized even-odd contour. Five empty/outer points trigger no events; inside, standard `PRESSED`/click/action/binding work. MCP changes the same node from a sector to a triangle — the active hit area changes together with the shape without rebuilding. Focus outline confirmed pixel-by-pixel.
- Following the owner's remark, arrows were replaced by separate geometric triangles. They are non-clickable and skipped by keyboard focus. Sectors have a uniform 6 px gap and soft corners; central OK is 132 px, side rockers are separated by a 4 px gap. The separate decorative arc was removed. The last `preview`/`save`/`show` edit was executed via real MCP on the running application without modifying the EXE or restarting. The data counter was preserved.
- The graphics site is served by NaWServer: the online Viewer displays a real LVGL BMP frame and forwards standalone pointer input with a watchdog. Native test checks real hit-test, pixels/bindings, 2 megapixels pre-allocation limit, 413, and recovery after shrinking the window. This is not an offline WASM renderer.
- Isolated headless Chrome loaded `/viewer`, received real 1280×800 frames and `AssistantPanel`. Model list was fetched on button click from the public OpenRouter API; no paid completion calls were made. Successful save, endpoint error, and recovery did not alter panel geometry or scroll.
- Assistant was verified with a mock provider against real MCP/NaWServer/`ProjectService`: 7 tool calls across 5 model rounds created and saved a button on the canvas and executed an event; the real LVGL counter showed 7.
- Endpoint/model/key settings are encrypted with real Windows DPAPI. Two independent processes verified Unicode/tamper, absence of plaintext in file/sidecars/public responses, and recovery after restart. A failing save yields `completion.ok=false` and keeps the previous ciphertext.

Checks: JavaScript 336/336; MCP unit 9/9; `contract:check` PASS; frontend production build PASS. Dedicated native tests for gallery, viewer, assistant, host-settings, standard components, and resize — PASS. Release build updated, both applications running. Local snapshots/measurements are in ignored `local`. Direct diagnostic read once encountered a closed reused keep-alive socket; a repeated safe GET over a separate connection succeeded. No automatic retries of mutating operations were added.

Documentation: [demo layout](../readme_graphics.md), [formats and geometry](../readme_graphics.md), [assistant](https://github.com/NaBrIks/NaCBORUIDesigner), [shared native component](../readme_native_components.md).
