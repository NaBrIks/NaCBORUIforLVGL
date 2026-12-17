# NativeViewer: RGB565 and First-Frame Preparation

[Русский](REVIEW_20261110_web_native-viewer-frame.ru.md)
Date: 2026-11-10. Fixed the shared browser LVGL tab and standalone `NativeViewer`.

Previously the viewer requested a frame every 200 ms and displayed any 503 as a connection loss. On S3, a ready snapshot is consumed by one successful delivery; the next request first requires preparation on a UI tick. Therefore normal warming would cause red status flashing between successful frames.

Now `NativeViewer` and Designer's local tools share `packages/project-codec/native-frame.js`: safe BMP preflight, bounded read, and at most two retries only for 503 JSON `frame_warming_up`/`frame_busy` with `Retry-After` 0–1 seconds. A single operation is capped at 15 seconds total; waiting is cancelled on Stop/pause/hide/origin change/view teardown. `native_view_interval_ms` metadata is read once per origin; preparation time is included within this interval. Ordinary connection errors remain visible.

Windows `BI_RGB32` and S3 `BI_BITFIELDS16` RGB565 are validated before browser decoding. For RGB565, `INFOHEADER40`, `offset66`, masks `f800/07e0/001f`, `DWORD stride`, and consistent dimensions are mandatory. There is no manual JS pixel transcoding. Designer leaves PNG encoding in its own WebView canvas.

Checks:

- 14 unit tests for frame/local tools — PASS: formats, padding, truncated masks, dimensions, warming/busy/ready, retry limit, other HTTP errors, cancellation in pause, and immutable total deadline.
- Production frontend — PASS, 208 modules; Designer bundle — PASS; embedded assets packaging — PASS, 15 files.
- Real hidden Windows LVGL/NaWServer and headless Chromium via `test-editor-preview.mjs` — PASS: Layout/LVGL, frame, passivity of pages/tabs, pause/resume, tab keyboard navigation, error/recovery without geometry shift, switching selected device, EN, and 1100 px width. Zero browser errors; project/runtime of both test processes unchanged, zero API writes.

Browser test artifacts reside in ignored `local/windows-editor-preview`. Separate hidden processes, temporary stores, and ports 0 were used; user applications were not restarted, and no physical input was performed.

Actual S3 after flashing was verified with a separate headless Chromium directly through the built-in editor — PASS. On S3, the editor is hosted at `/`; `/editor/` is the Windows demo route and returns 404 on S3. The scenario read the project from the device into the editor and selected a document read-only. The `"Layout"` tab did not request frames; LVGL received and decoded two consecutive snapshots 800×480, BMP16 RGB565, 768,066 bytes, `offset66`, `BI_BITFIELDS`, and the expected masks. Three standard 503 responses with `Retry-After: 1` were observed. Viewer states: `"Connecting…" → "Connected"`, without a red error. The image fit completely in the preview area; after returning to `"Layout"`, frame requests stopped.

Project revision, root shell page, and selected nested setup page matched before and after. API writes and render WS sends — 0; browser exceptions — 0. The screenshot was visually inspected: Setup with top status bar and bottom menu is indeed visible even though another document is selected in the editor. This confirms tab passivity. Report and screenshot reside in ignored `local/s3-native-viewer`. A separate temporary Chromium profile was used; the owner's applications were not restarted. The check verifies software transport and browser display of the actual framebuffer; physical LCD/camera were not tested by this check.
