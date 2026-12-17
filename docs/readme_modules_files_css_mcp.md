# Editor modules, files, and CSS

[Русский](readme_modules_files_css_mcp.ru.md)

## Where the editor is stored

The Vue application builds into HTML, JavaScript, and CSS. `tools/pack_assets.mjs` gzips HTML and `dist/assets` and generates `assets.generated.hpp`. The S3 stores `const uint8_t` arrays in Flash and serves them over HTTP with `Content-Encoding: gzip`. Decompression and the editor run in the browser. The full unpacked editor does not sit in S3 RAM; HTTP/WS use working buffers and connections. Documents are stored in browser `localStorage` and explicitly exported files, and are not written automatically to device Flash.

The `dist/reference` manuals are available on the PC and are not embedded into firmware. After packing, `assets.manifest.generated.json` lists each embedded file along with its uncompressed and Flash sizes. Measurements: [report](reviews/REVIEW_20261022_web_modules-files-css.md).

## Layout and real LVGL

The shared preview panel provides **Layout / LVGL** tabs (Russian UI: `"Макет"` / `"LVGL"`). "Layout" is the existing CSS approximation of the selected document with node selection, dimensions, grid, and in-container viewing. "LVGL" uses the existing `NativeViewer`: it displays the running application's actual display, including real fonts, resources, custom components, bindings, and nested pages. It is neither an in-browser renderer of the selected document nor an automatic push to the device.

The target address comes from the editor's shared connection rather than the site origin. The device must advertise `native_view: true` in `/api/info` and serve `/api/view/frame`. On disconnect or address change, the old frame is hidden; stale responses from a previous connection are discarded. If the frame API is unavailable, the tab explains why while "Layout" remains usable. S3 serves the same endpoint; real RGB565 output and Chromium viewing are verified. The embedded S3 editor opens at `/`.

The embedded viewer is passive: it does not forward pointer events, does not save the project, and does not trigger show/preview when selecting a page or tab. To display a document, click the existing "Preview on device" button. Auto apply continues reacting to document edits. Standalone `/viewer` retains interactive pointer input.

The tab requests frames directly from the selected device. The "Show while downloading" toggle switches between two display modes. By default, a new frame replaces the previous one only after full validation. In the second mode, received rows appear incrementally. The progress indicator works in both modes. Pausing or closing the tab stops frame fetching.

Devices with `native_view_packets: true` in `/api/info` stream `LVF1` records. Each record carries coordinates, revision, scene epoch, and up to 4096 bytes of RGB565. `?since=<revision>` requests only changed regions. HTTP 204 indicates the frame matches the previous one. The decoder checks bounds, ordering, and end-of-stream. On truncation, a partial update rolls back and the next request fetches a full frame. Devices without `LVF1` support continue serving BMP, including Windows `BI_RGB32` and S3 `BI_BITFIELDS16`. Preview limits are 2,097,152 pixels and 8,388,662 bytes per frame.

The S3 captures its first snapshot on demand: expected HTTP 503 JSON `frame_warming_up` and `frame_busy` responses with `Retry-After` of 0–1 seconds retry up to twice within a single 15-second frame request. Until retries are exhausted, those are not treated as link failures, so status does not flash red on every capture. Other errors do not retry within a request. Polling interval comes from `native_view_interval_ms` on first connection to an origin; preparation time already counts toward that interval. Pausing, hiding the tab, switching devices, or closing the viewer cancels the in-flight request. PNG encoding for model tools runs inside the WebView canvas. [Windows and real S3 verification](reviews/REVIEW_20261110_web_native-viewer-frame.md).

Browser CORS/Origin checks remain active. The Windows `NaWServer` API accepts requests only from its own origin: open `/editor/` on the same address and port. Another address in the connection field is not proxied through the site server or substituted with its frames. Access policy of other devices is determined by their own APIs.

Repeatable Windows + Chromium check:

```powershell
npm run build
npm run player:test-editor-preview -- PATH_TO_PLAYER_EXE PATH_TO_CHROME_EXE
```

The test launches two hidden players with temporary stores and a separate headless Chromium instance; HTTP/WS is served by real `NaWServer`. It verifies passivity, target selection, frame recovery, and layout stability on error. Neither the owner's mouse/keyboard nor the working project is touched.

## Independent parts

| Module | Responsibility |
|---|---|
| `packages/style-codec`, `packages/screen-codec` | Shared validation and bidirectional wire codecs |
| `packages/document-io` | Document ↔ JSON/CBOR bytes, without file API |
| `packages/css-codec` | Restricted CSS ↔ document properties, without DOM/network |
| `frontend/src/modules/document-files` | Browser file load and save |
| `frontend/src/modules/css-transfer` | CSS from file/clipboard, diagnostics, and apply |
| `src`, `include/lvgl_cbor` | Native LVGL/TinyCBOR core, without editor/MCP |

`App.vue` remains composition. Codecs do not depend on Vue. Files and the browser share the exact same validation and serialization. ABI v3/v2, runtime component registration, and the cursor executor did not change.

## JSON and CBOR

Screen and named-style editors expose a JSON/CBOR format selector, "Save ↓" ("Save file"), and "Load ↑" ("Open file"). The loader accepts both formats regardless of the chosen save format. JSON holds the editable document; CBOR holds a native packet of the current ABI ready to pass to the executor. Import restores the editable document, including generated button captions.

The file is validated completely before replacing the document. On error, the original document is preserved. JSON is limited to 2 MiB and CBOR to the protocol packet limit; with a connected board, its actual capabilities and limits are checked. Truncated, foreign, corrupted, or invalid UTF-8 inputs are rejected. An arbitrary command ordering unrepresentable in declarative JSON is never silently reordered.

A file holds a single screen or a single named style, not an entire workspace archive. Loading updates the editor's document. With "Auto apply" enabled it is then pushed to the device along the normal path; otherwise click "Preview on device" ("Apply on MCU").

## CSS

Open "CSS · import / export". Paste with Ctrl+V or open a `.css` file. The panel lists resolved properties or errors with selector, property, and line number. "Apply CSS" activates only after the entire input validates cleanly. Export saves `.css` and displays the text; "Copy" uses the clipboard API. If the browser blocks clipboard access, select the text and press Ctrl+C.

Selectors: `#node_id`, type name (`label`, `button`, `obj`), `*`, `:root`, comma-separated lists. Allowed pseudo-classes: `:pressed`, `:checked`, `:focused`, `:focus-visible`, `:disabled`, `:user-1..4`; parts `::main`, `::scrollbar`, `::indicator`, `::knob`, `::selected`, `::items`, `::cursor`. Combinators, classes, and attributes are not supported. IDs consist of letters, digits, `_`, `-`. For a named style, supply bare declarations or a `:root`/`*` block; states and parts apply to the object.

Supported subset:

- `width`/`height`, `min`/`max`, `left`/`top`: integer `px`, percentages; `fit-content` for LVGL content sizing.
- `padding`/`margin` and sides, `gap`/`row-gap`/`column-gap`, `border-width`/`radius`, `outline-width`/`offset`, `letter-spacing`: integer `px` (unitless zero allowed).
- `color`/`background-color`/`border-color`/`outline-color`: 3/4/6/8-digit hex, `rgb`/`rgba` with integer RGB, `black`/`white`/`red`/`green`/`blue`/`yellow`/`gray`/`grey`/`transparent`. Alpha maps to the corresponding LVGL opacity.
- `border`: `<px> solid <color>`, `opacity` `0..1`, `text-align`, `direction`.
- `display` `block`/`flex`/`grid` sets layout. Grid tracks are set in the editor/JSON; invalid Grid is rejected by the shared validator.
- `flex-direction`, `flex-flow` with `wrap`/`wrap-reverse`, `flex-grow`, `justify-content`, `align-items`, `align-content`. `stretch` and complex reverse-direction combinations are not emulated.
- `font-family` must match the exact name of a registered resource. `font-size` `14`/`20`/`28px` selects `default`/`montserrat_20`/`montserrat_28`; resource availability is checked against board capabilities.

`!important`, selector specificity across supported selectors, and rule order are respected. On merge, compound LVGL setters are expanded. CSS alters styling of existing objects; tree structure and text remain intact. Unsupported properties, `@`-rules, `url`/`var`/`calc`/`expression`, nested rules, and unknown selectors/resources block import. Nothing is loaded from the network. Export likewise refuses silent data loss: styles outside the subset or referencing named styles require JSON/CBOR.

Exporting a named style that uses `copy`/`merge` also requires JSON/CBOR: CSS does not expand inherited values from an unknown base style. To get standalone CSS declarations, remove composition first or provide the full set of properties. CSS import preserves existing document composition.

```css
#root { padding: 24px; background-color: #17252d; }
#content { border: 2px solid #36b58c; }
#level::indicator { background-color: #36b58c; }
#level:pressed::indicator { opacity: 0.7; }
```

## Disabling

Browser build, PowerShell:

```powershell
$env:VITE_LVGL_CBOR_FILES='false'
$env:VITE_LVGL_CBOR_CSS='false'
npm run build
```

The flags are independent. When `false`, the bundler drops the dynamic `import` and JS chunk of the module. Clear the environment variables before a full build. Shared base styles remain in the shell.

Exclude the embedded site completely:

```powershell
./tools/build_s3.ps1 -WithoutEditor
# examples/s3_style_lab/.pio/build/s3-no-editor/firmware.bin
```

`LVGL_CBOR_EMBED_EDITOR=0` excludes site byte arrays and the HTTP assets handler. APIs, WS, executors, and external PC connections remain active. In your own integration you can omit the demo HTTP server altogether: the core has no dependency on it. Full build sequence: `npm run build`, `node tools/pack_assets.mjs`, `./tools/build_s3.ps1`.

## MCP status

Designer works directly with the device's HTTP/CBOR API by default. On Windows, [the player's embedded MCP and Designer's external MCP](readme_mcp.md) are available separately.
