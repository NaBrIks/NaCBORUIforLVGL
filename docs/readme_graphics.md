# LVGL graphics: what CBOR exposes and what makes sense for an MCU

[Русский](readme_graphics.ru.md)

Verified 2026-11-07 against pinned LVGL **9.6.0**, current screen ABI v3, the C++ executor, and S3/Windows profiles. This is an analysis of existing capabilities and development directions. Under a subsequent owner assignment, a dedicated Windows gallery of real LVGL decoder/vector/Canvas paths was added. The shared MCU ABI was not extended; comparative FPS/frame times on the MCU were not measured.

For an instrument panel on a constrained MCU, a sensible baseline is **ordinary widgets, lines and arcs for changing readings, and prepared raster assets for complex decoration**. SVG and full vector paths should be enabled only for a concrete need. A smooth chart does not require converting the entire UI to SVG.

## Vector, raster, and curves are different layers

Vector stores geometry: points, path commands, contours, fills. Raster stores ready pixels. On a standard LCD, pixels are sent to the display in both cases: geometry must be rasterized first. CBOR itself does not change that rasterization cost: it compactly carries the description, while LVGL renders it.

`lv_draw_line`, `lv_draw_arc`, borders, and corner radii already deliver geometric graphics without full SVG/ThorVG. That differs from LVGL's optional Vector API for composite paths with Bézier curves, complex fills, and transforms. The tested S3 profile uses software rendering; no hardware vector draw unit is attached. Software renderer capabilities are documented in the [official Draw Units documentation](https://lvgl.io/docs/open/main-modules/draw/draw_units).

A smooth curve has two practical representations:

- **A polyline with sufficiently dense points.** A Bézier shape can be computed once on the PC, stored as XY points, and displayed with existing `line.points`. The MCU performs no curve math; only segment drawing remains. When size or shape changes, points must be updated. This is an approximation, not an exact vector contour.
- **Quadratic/cubic Bézier path.** Anchor and control points are stored; the renderer generates curve pixels directly. LVGL provides `lv_vector_path_quad_to` and `lv_vector_path_cubic_to`; our CBOR ABI does not export them yet. See the [pinned Vector API](https://github.com/lvgl/lvgl/blob/v9.6.0/include/lvgl/draw/lv_draw_vector.h).

Do not confuse visual smoothing with measurement averaging. Interpolation alters appearance between samples; filtering alters the values themselves. An arbitrary spline can draw a peak between samples that never existed in the data. For technical measurements, the baseline option is a polyline; if smoothing is needed, choose an algorithm without overshoot and keep the raw values. Missing samples must remain gaps rather than being bridged by a pretty curve.

## What exists and what is missing in our ABI

"Native" below means standard C++ component registration via `WidgetRegistry` with a factory, executor, and machine-readable method catalog. This is an existing extension point, not a promise of an already-written adapter. Actual availability is determined by a build's capabilities.

| Mechanism | LVGL 9.6.0 | Our CBOR today | Native path / limit | S3 and Windows profiles |
|---|---|---|---|---|
| Rectangles, backgrounds, borders, radii, colors | Present | `obj` and exported style ABI v2 properties | No extra code needed for contract properties | Normal software renderer |
| Line / polyline | `lv_line` | `line`, `points`: 2–256 integer XY | Point buffer owned by runtime; coordinates −32768…32767 | Available |
| Arc and circular scale | `lv_arc`, draw arc/rect | `arc`: range/value/angles/bg_angles/rotation/mode; circle possible via object style | Low-level `lv_draw_arc` inside native draw callback | Available |
| Image, rotation, scale | `lv_image` | `image.src/scale/rotation` | `src` is the name of an already-registered `const void *` resource | Widget available; decoders depend on build |
| Arbitrary draw commands: line, triangle, text, arc | Draw API | No generic CBOR draw-command stream | Already used by S3 native components | Primitives available |
| Canvas: drawing into an owned pixel buffer | `lv_canvas` | No built-in canvas type/methods | Needs a native adapter with explicit ownership and buffer cap | Compiled into LVGL, not exposed via our ABI |
| LINE/BAR/SCATTER charts, multiple series | `lv_chart` | No generic chart adapter | A component with bounded series can be registered | Compiled into LVGL, not exposed via our ABI |
| Smooth `LV_CHART_TYPE_CURVE` | Present | No chart adapter | Uses Vector API; with vector disabled in 9.6 sources it falls back to LINE | Disabled on S3; enabled in Windows gallery |
| Composite path, quadratic/cubic Bézier, stroke/fill | Vector API | No path commands | Needs a bounded native adapter and suitable draw unit | S3: disabled; Windows gallery: enabled |
| SVG Tiny 1.2 | Parser/renderer and SVG image decoder | No inline SVG or SVG resource loading in project ABI | After separate enablement, can be an image resource or native draw | S3: disabled; Windows gallery: enabled |
| Lottie | `lv_lottie` + ThorVG; separate legacy Rlottie integration | No | Needs adapter, renderer, and frame buffer | Lottie/Rlottie disabled |
| Our history plot | LVGL primitives | `demo:history_plot`, `series` method | Windows-only example: label + 32 samples, polyline; not `lv_chart` | Registered on Windows, not promised on S3 |
| Our speedometer / radar | Draw API | `lab:speedometer`, `lab:radar` catalogs | S3 native examples; geometry driven by their C++ code and published parameters | Separate demo components |

A feature existing in the full LVGL manual does not mean a corresponding command exists in NaCBORUIforLVGL. And a widget compiled into LVGL does not mean it is registered in our runtime.

During the analysis, a validation gap was found and fixed: previously the PC codec restricted `line.points` to 2–256 points, while C++ checked memory budget and coordinates. Now the generated line handler checks the same bounds before allocating/copying the point array. Generic `PointSpan` for third-party native components is not narrowed. [Raw-CBOR native regression](../tests/native/screens.cpp) constructs wire packets directly: 2/256 points are accepted, 1/257 are rejected, and the previous screen and line are preserved. Existing `screen_runtime_tests` passed; the wire ABI and hash did not change. Future path/chart components must similarly check their bounds on the MCU.

Verifiable project sources:

- [screen ABI v3](../contracts/screen-api-v3.json) and [style ABI v2](../contracts/style-api-v2.json): actual types and commands.
- [Executor](../src/widget_dispatch.cpp), [argument and resource ownership](../include/lvgl_cbor/widget_execution.hpp), [WidgetRegistry](../include/lvgl_cbor/widget_registry.hpp).
- [S3 primitives](../examples/s3_style_lab/main/native_widgets/drawing.hpp), [speedometer](../examples/s3_style_lab/main/native_widgets/speedometer.hpp), [radar](../examples/s3_style_lab/main/native_widgets/radar.hpp).
- [Windows history plot](../examples/windows_player/src/history_plot.cpp) and [Windows LVGL profile](../examples/windows_player/lv_conf.h).

The label "Vector" on the demo speedometer refers to a geometric drawing. It is not evidence of enabled `lv_draw_vector`/ThorVG: it draws ordinary lines, arcs, a needle triangle, and labels through a draw callback.

## Bézier chart and arbitrary vector drawing

For a chart, values, time scale, history window, gaps, and axis range matter more than the graphics path format. History belongs to the data source/module; the widget displays it. Switching pages must not wipe measurements. The existing Windows history plot already follows this separation.

LVGL `lv_chart` provides its own series and SHIFT/CIRCULAR modes, external value arrays, and a dedicated LINE optimization when points exceed horizontal pixel count. For LINE it preserves min/max within each pixel column. CURVE requires the vector renderer. See [official Chart](https://lvgl.io/docs/open/widgets/chart). In the pinned source, the [CURVE branch](https://github.com/lvgl/lvgl/blob/v9.6.0/src/widgets/chart/lv_chart.c) checks `LV_USE_VECTOR_GRAPHIC` and draws LINE when absent. Therefore, merely choosing CURVE in a future CBOR adapter is not enough.

For a live changing chart, the best first step is a small generic `lv_chart` adapter or extending a bounded plot rather than exporting all of SVG. For a static decorative curve, a precomputed polyline or image is enough. A potential Bézier path is useful for drawings that genuinely keep changing shape or scale; it is an independent optional capability.

## Memory and CPU cost

Below is raw data arithmetic, not whole-program measurements. Stride, alignment, object fields, allocator, decoder, draw layer, and cache require additional memory. Any single such buffer does not replace the mandatory display buffers.

| Data | Payload size without overhead |
|---|---:|
| 128 float32 values | 512 B |
| 128 float32 values + 128 timestamp64 + validity bitmask | 1552 B |
| N `line` points | `N × sizeof(lv_point_precise_t)`; with two 32-bit coordinates, 256 points = 2048 B |
| 32×32 RGB565 icon | 2048 B |
| 32×32 A8 icon mask, color set separately | 1024 B |
| 100×100 ARGB8888 canvas/frame | 40,000 B, about 39.1 KiB |
| 200×100 ARGB8888 canvas/frame | 80,000 B, about 78.1 KiB |
| Full 800×480 RGB565 | 768,000 B, 750 KiB |
| Full 800×480 ARGB8888 | 1,536,000 B, 1500 KiB |

Canvas keeps pixels in a buffer tied to its lifetime. When the owner is deleted, a dynamic buffer is freed; a temporary array on a handler's stack is unsuitable. This is explicitly documented in [Canvas](https://lvgl.io/docs/open/widgets/canvas). Lottie additionally holds the animation and rasterizes the current frame into an allocated buffer; see [Lottie](https://lvgl.io/docs/open/widgets/lottie).

A vector path itself can take less space than a large image, yet the parser, operation list, control points, and renderer working memory also carry a cost. In LVGL 9.6, vector path containers can reallocate as they grow. For a future MCU adapter, upper bounds must be checked before building a path rather than assuming the source SVG/CBOR is small.

SVG has no universal requirement to always hold a full ARGB raster: in [decoder 9.6](https://github.com/lvgl/lvgl/blob/v9.6.0/src/image/svg/lv_svg_decoder.c), a prepared draw list is built and can be cached. Parsing cost and re-rasterization cost are distinct. Saving the path/draw list eliminates repeated parsing, but does not make redrawing a changing frame free.

For CPU load, segment count, changed-pixel area, stroke width/antialiasing, opacity, layers, shadows, and refresh rate all matter simultaneously. A simple path can be cheaper than a large transparent image; a complex SVG redrawn every frame can cost more than a prepared image. Format alone does not determine the winner. PSRAM adds capacity, but does not eliminate pixel access and blending cost. A Windows test is not a speed benchmark for ESP32.

## Practical choice

| Task | Preferred first option |
|---|---|
| Changing digits, status color, fill, needle position | Regular LVGL widgets/primitives and bindings; update only the affected object |
| One to a few live charts | Bounded series, polyline, point count matched to visible resolution; peak-preserving decimation |
| Complex logo/decoration at a fixed size | Prepared raster; compact mask + color for a monochrome icon |
| One decoration in a few known sizes | A few pre-generated sizes or one appropriately sized raster; weigh Flash vs. RAM/CPU |
| Rarely changing curve | Compute/tessellate when data or size changes and reuse the points |
| Required arbitrary scale/shape, complex contours | Optional Vector/SVG profile with an operation budget and dedicated verification on target MCU |
| Decorative animation | Start with simple angle/position/value changes; add Lottie when the effect justifies the buffer and renderer |

Cache only what is actually reused: computed points, a parsed path, or a small prepared raster. Holding all variants and all sizes at once saves CPU at the expense of RAM. Explicit limits and lifetime cleanup per instance are sufficient; a separate generic caching subsystem for a single chart is unnecessary.

In practice a hybrid fits well: **raster dial/decoration + geometric needle, regular text, and data-driven chart**. Rotating the needle does not re-decode the background. However, LVGL and layout still determine the final redraw area: a minimal CBOR command alone does not guarantee minimal redraw area.

## What prevents changing the entire look via document alone

CBOR already changes the tree of registered components, nesting, Flex/Grid, colors and supported styles, labels, states, and published parameters of native components. It does not inject executable C++ or a missing decoder.

Currently `image.src` resolves the name of an existing resource rather than an arbitrary path, URL, or raw pixels inside the document. Therefore, transferring a full new icon set requires a separately designed resource entry with format, dimensions, owner, and decoding limits. That is a resource-layer boundary, not a CBOR limitation. LVGL Image itself has broader capabilities than our exported method: [Image](https://lvgl.io/docs/open/widgets/image).

When adding new inputs, the minimal directions are:

1. **Chart:** series/point count, axes, units, data, and gaps; value schema published via the shared catalog. History/averaging remain with the source rather than being recreated for every visible chart.
2. **Image resource:** format, dimensions, available storage, and explicit byte/decoded-area limits. One registration/load, then references by name.
3. **Only when genuinely needed — path:** a small finite set of move/line/quad/cubic/close, stroke/fill, bounded segments and coordinates. Pure renderer data, with no scripts or arbitrary callbacks from documents.

All three should be integrated through existing contracts/capabilities and native registration. No separate engine, dedicated speedometer MCP, or graphics-only copy of the data registry is needed. Color schemes should drive semantic styles rather than requiring regeneration of every geometric asset.

## Flags and sources

For the pinned version, the correct flag name is **`LV_USE_VECTOR_GRAPHIC`** (singular). Software vector rendering needs `LV_USE_MATRIX`, `LV_USE_VECTOR_GRAPHIC`, and `LV_USE_THORVG`; `LV_USE_THORVG_INTERNAL` selects the bundled ThorVG implementation. SVG additionally requires `LV_USE_SVG`; Lottie requires `LV_USE_LOTTIE`. Another capable hardware draw unit replaces the software ThorVG path, but does not appear merely from toggling a flag.

Web guides sometimes retain older `_EXTERNAL` names or incomplete dependency lists. Authoritative for this build are [lv_conf_template.h from tag v9.6.0](https://github.com/lvgl/lvgl/blob/v9.6.0/lv_conf_template.h), [Vector API checks](https://github.com/lvgl/lvgl/blob/v9.6.0/src/draw/lv_draw_vector.c), and the actual target config. In the S3 MCU profile, vector/ThorVG/SVG/Lottie are off. The Windows gallery separately enables vector/ThorVG/SVG; Lottie remains off. Editing a document/CBOR alone cannot enable a decoder absent from the build.

LVGL's SVG parser targets SVG Tiny 1.2, not a full browser HTML/CSS/SVG environment. Official loading and draw-event examples are in [SVG Decoder](https://lvgl.io/docs/open/libs/image_support/svg).

See also: [native components](readme_native_components.md), [bindings](readme_bindings.md), [Windows player](readme_windows_player.md).

## Implemented Windows gallery

[graphics-gallery.json](../examples/windows_player/graphics-gallery.json) is a standalone Project for the `graphics` profile, without system monitor, CPU/GPU, Overview, or Data pages. The bottom menu opens five ordinary nested pages:

| Page | Contents |
|---|---|
| Raster | 12 samples: RGB565/RGB888/XRGB8888/ARGB8888, A8, I4, BIN, PNG, JPEG, BMP, GIF, and Canvas |
| Vector | 7 samples: two Tabler SVGs, a custom 21-path multicolor SVG, and a quadratic/cubic/polyline/cached-raster comparison |
| MCP Canvas | Empty regular screen with one root container; an agent can assemble its own component tree here via the same Project API |
| Remote | Shaped D-pad, CH/VOL, and side keys; generic polygon button, regular screen events, bindings, and styles |
| Settings | Four schemes and ordinary generator/level/counter demo controls |

The original system `demo.json` is not replaced. Base layout is 1280×800: samples in each group are visible together. When the window shrinks, Flex wraps samples; vertical scrolling belongs to the respective page, not the shell. All 19 samples share **the exact same checkerboard backdrop** — a shared RGB565 resource and an ordinary `image` placed behind the image/curve in the tree. Transparent regions of native samples/Canvas do not paint over it. The samples are labeled in Russian: `"непрозрачное"` (opaque), `"альфа 0..255"` (alpha 0..255). A8 stores only an alpha mask, with color set by style. JPEG, the chosen BMP/RGB565/I4, and our GIF are opaque; our GIF carries no arbitrary alpha. PNG/ARGB/A8 and Canvas show transparency. The GIF has eight 120 ms frames; its independent LVGL timer does not stop with the generator.

The custom MIT `landscape.svg` contains 21 colored SVG paths: hill layers, quadratic/cubic curves, sun, trees, birds, and a house. This is genuine source SVG parsed and drawn by LVGL, without pre-rendering to PNG.

The remote control is described completely by the Project document: four arc-shaped sectors around a regular circular OK button, CH/VOL pairs, and side keys. Each shaped button's outline is a normalized `props.points` list. Labels are regular LVGL labels; D-pad arrows are separate triangular polygons, completely independent of fonts. Shared Project style `screen:remote.arrow` sets `#1b1b1b` on them. Decorative arrows have no events, `CLICKABLE`/`CLICK_FOCUSABLE` are disabled, and the `DISABLED` state excludes them from standard LVGL keyboard focus traversal without changing appearance since those shapes have no disabled styles. The [Project generator](../examples/windows_player/tools/graphics_gallery.mjs) only prepares JSON data: outlines of sectors, semicircular rockers, and hexagonal keys. MCP can supply any other valid outline without invoking the generator or rebuilding the app. The arcs and four corner fillets of each sector use 46 points. A ~6 px gap maintains constant width along outer and inner edges; outer radius 154 px, inner 78 px, OK diameter 132 px, and radial gap 12 px. Corners have ~6 px fillets precomputed by the generator. There is no special "remote sector" C++ function.

The generic optional component [ui:polygon_button](../examples/common/polygon_button/polygon_button.cpp) (`id=514`, `abi=polygon-1`) has no knowledge of button names, angles, directions, radii, or actions of this remote. C++ holds only a closed polygon path, the regular LVGL button class, and `ADV_HITTEST` on the same path. [catalog.json](../examples/common/polygon_button/catalog.json) publishes the `points` method, bounds of 3..128 points, and coordinates 0..1000 on both axes. Before allocating `PointSpan` storage, the native handler checks these bounds; the shared SDK retains points until instance destruction or replacement by a successful binding. Object width and height scale one point list simultaneously for drawing and hit-testing.

Fill is explicitly even-odd; hit-test uses the same even-odd algorithm, including concave and self-intersecting contours. Border/stroke participate in the active hit region with tolerance `max(0.5 px, border_width/2)`, clamped to the LVGL object's rectangular bounds. Empty corners of that rectangle do not trigger clicks. This uses LVGL's standard extension hook: after checking object bounds, the engine invokes `LV_EVENT_HIT_TEST` when `ADV_HITTEST` is enabled — see [lv_obj_hit_test v9.6.0](https://github.com/lvgl/lvgl/blob/v9.6.0/src/core/lv_obj_pos.c). It is a genuine LVGL pointer target, not a rectangular button behind SVG or a custom UI event engine. `clicked`, `long_pressed`, standard `PRESSED`/`DISABLED`/`FOCUS_KEY` states, and MCP events flow through the existing engine.

MAIN `bg_color`/`bg_opa` and `border_color`/`border_width`/`border_opa` drive the shape; state styles are read normally. `outline_width`/`color`/`opa` draw focus along the same contour instead of border, with width `max(border_width, outline_width)`; focus does not expand the hit-area. `outline_pad` does not perform a geometric offset. The polygon defines the background and hit-area, but **is not a clip-mask for arbitrary children**: child labels are positioned inside the shape by the Project itself and are non-clickable. Rectangular button radius, shadow, and background image do not turn into arbitrary SVG effects in this minimal component.

OK/STOP toggle `demo.running`; +1/+10/RESET invoke `demo.step`/`demo.reset`, click count comes from `demo.clicks`, and the mini-arc and speed digits bind to `demo.speed.kmh`. Specific CH/VOL/HOME/MENU/BACK assignments in this demo are likewise set by normal document events. The small decorative arc was removed; speed remains a regular bound text label. An agent can change the point list, dimensions, styles, labels, and actions through MCP. The status bar receives the real viewer address and MCP name from `host.connection.site`/`mcp`; ports are not hardcoded into the Project.

In Settings, scheme selection and ordinary demo bindings remain: generator, level, and counter. LLM settings, API key fields, chat, and `assistant.*` sources do not exist in the demo. The external [SPLA Designer](https://github.com/NaBrIks/NaCBORUIDesigner) works with this app via Direct API, data catalog, and frame stream. `/viewer` shows real LVGL and accepts pointer input; `/editor/` opens the shared editor.

The primary image samples are standard `image` nodes of our ABI using standard LVGL decoders. BMP and BIN open through LVGL's standard memory filesystem. SVG goes through the real LVGL SVG parser/vector renderer; there is no raster substitution for SVG. This demo's resources are still registered in C++ code, and their names appear in capabilities. This does not implement inline/URI resources inside a Project.

The small registered `demo:graphics_sample` is **our Windows-only native example**, not a standard generic canvas/path ABI. Its `mode` and `progress` methods are published via the common metadata catalog. It uses standard LVGL vector, line, Canvas, and GIF APIs; the comparison curve geometry is fixed in demo code. The marker binds to autonomous `demo.speed.kmh` via a standard binding. The GIF has its own LVGL timer and keeps running when the generator is paused. The cached raster refreshes its tint on scheme switches.

Explicit flags in [Windows lv_conf.h](../examples/windows_player/lv_conf.h):

| Flag | Value / purpose |
|---|---|
| `LV_USE_FLOAT`, `LV_USE_MATRIX`, `LV_USE_VECTOR_GRAPHIC` | 1, geometry and Vector API |
| `LV_USE_THORVG`, `LV_USE_THORVG_INTERNAL` | 1, LVGL's bundled software vector renderer |
| `LV_DRAW_THREAD_STACK_SIZE` | 32 KiB, required minimum for this LVGL configuration with ThorVG |
| `LV_USE_SVG` | 1, SVG parser/decoder |
| `LV_USE_LODEPNG`, `LV_USE_TJPGD`, `LV_USE_BMP`, `LV_USE_GIF` | 1, bundled decoders/animation |
| `LV_USE_FS_MEMFS`, `LV_FS_MEMFS_LETTER` | 1 / M, reading embedded BMP/BIN as files |

The BIN decoder belongs to LVGL's regular image subsystem; BIN is its existing format, not a new NaCBORUIforLVGL format. Additionally, CMake enables building the bundled ThorVG. External libjpeg/WebP/FFmpeg and Lottie were not added. These Windows settings are not carried into MCU firmware.

Sources and licenses: [assets NOTICE](../examples/windows_player/assets/graphics/NOTICE.md), [custom raster/GIF/BIN generator](../examples/windows_player/tools/generate_graphics_assets.py), [page generator](../examples/windows_player/tools/graphics_gallery.mjs), [native sample](../examples/windows_player/src/graphics_gallery.cpp), [metadata](../examples/windows_player/graphics-sample.json). Tabler SVGs come from the official repository with exact commit and full MIT notice. All custom samples are MIT. Runtime dependency licenses remain separately under the selected LVGL tree.

## Proposal for MCU resources: two sources, existing LVGL formats

This is a discussion direction, **not yet an accepted or implemented Project schema**. Logically, two ways to feed bytes into the single LVGL image/GIF/SVG path suffice:

1. Embedded binary resource: a CBOR byte string holding an already-supported file/image format. In JSON representation, binary conversion is handled by the shared codec. This is neither an array of decorative pixel commands nor a new image format.
2. Resource reference, e.g. `fs://hand.gif`. The application resolves the URI, supplying permitted bytes or a registered LVGL filesystem path. A string does not grant automatic access to arbitrary files, HTTP URLs, or raw memory. The URI provider and lifetime belong to the application.

The artwork itself can be chosen by task: LVGL BIN for prepared pixels, PNG for lossless/alpha, JPEG for non-alpha photos, GIF for simple animation, SVG for scalable geometry only when a vector profile is enabled. The format must not introduce a second renderer alongside LVGL.

For a future resource catalog, useful metadata includes name/purpose, format, width/height, encoded byte size, alpha, animated/frame count, and available decoders. Decoded area and working memory are accounted separately from file size. Byte limits, dimensions, frame/op counts, and SVG depth must be checked before allocation. Inline bytes live at least as long as the LVGL object reading them; a URI cache has an explicit total budget and eviction. All resources resolve through one provider regardless of whether they came from inline bytes or a URI.

No `ResourceURI`/inline Project schema was added in this task: the Windows gallery proves the capabilities and costs of LVGL paths, while its compiled resources are a temporary way to demonstrate them to the owner. Selecting baseline MCU flags remains a separate decision after review and target-board measurements.

### Running, disabling, and actual acceptance of the gallery

`npm run player:graphics` launches the standalone Windows graphics demo (`graphics` profile); the system demo remains a separate profile. For repeatable headless acceptance without window input:

```powershell
node examples/windows_player/test-graphics.mjs <build>/Release/nacborui_player.exe
```

CMake option `LVGL_CBOR_GRAPHICS_GALLERY` defaults to `ON`. Setting `-DLVGL_CBOR_GRAPHICS_GALLERY=OFF` excludes gallery registration/resources/source and heavy Windows decoder/vector flags; regular `demo.json` remains available. `LVGL_CBOR_HAS_GRAPHICS_GALLERY` is an internal compile definition aligning `lv_conf.h` with that choice for LVGL and the app. Individual decoders remain standard LVGL flags; the full gallery Project expects its complete set of samples and reports an error if a decoder is unavailable. This is a build-profile switch, not stealth engine loading from CBOR.

Current acceptance of the split profile is run by [test-graphics.mjs](../examples/windows_player/test-graphics.mjs): a real hidden Win32/LVGL instance and native NaWServer. An earlier version of the check used the removed MCP bridge and requires updating; the results below belong to that dated acceptance prior to removal. At that time checks verified decoded pixels of every sample, identical checkerboard, transparent PNG/ARGB/A8 corners, exact BIN/RAW match, independent GIF animation, schemes, and regular remote events. The empty canvas is populated via MCP `preview_project`; the new button dispatches a standard action and updates a bound label. This verifies the Windows profile's functionality, not an FPS benchmark or S3 hardware acceptance.

Acceptance on 2026-11-08 passed against a real hidden Win32/LVGL instance:

- The 12 raster and 7 vector samples have real decoded/rasterized pixels; both pages fit entirely within 1280×800 between status bar and menu (76 and 49 explicit nodes respectively), without scrolling;
- The checkerboard is identical across all 19 samples; opaque RAW/BIN/JPEG/BMP/I4 cover it with their pixels, while transparent corners of PNG/ARGB/A8 show it through;
- Real BIN and RAW RGB565: **0 differing pixels**; GIF with generator stopped changed hundreds of pixels between two frames;
- Regular remote events executed over real stdio MCP → native NaWServer → DataRegistry/runtime; reset/+1/+10 yielded counter 11, STOP/OK updated the source and the central button's `CHECKED` state;
- HTTP pointer via `/api/view/input` confirmed five empty corners/gap produced no events, while inside the sector produced `PRESSED` and triggered the action. MCP changed that same node's `points` from a sector to a triangle: the old interior point stopped hitting, the new interior point triggered; `send_event` preserved the same action. `FOCUS_KEY`/`styleRules` modified via MCP produced a visible outline along the triangle;
- The initial canvas had one empty root; `preview_project` via MCP added a regular +7 button and a bound label, whose event updated the counter to 18; reading back the saved Project confirmed preview did not persist edits;
- Four schemes applied cleanly and all labels stayed visible; password inspect returned `[redacted]`; `bindingErrors`/`queueDropped` were zero, stderr was empty;
- The process stayed hidden and exited cleanly. Neither mouse, keyboard, nor S3 were used for this check.

Actual `raster-cream`, `vector-dark`, `controller-dark`, `controller-pressed`, `controller-mcp-triangle`, and `settings-dark` captures were inspected; stretching of the last sample and a long GIF caption were fixed based on them. Measurements and frames reside in ignored `local/windows-graphics-gallery`. This verifies the new split graphics Project; the earlier single-page acceptance is no longer used in its place. External model network responses and provider uptime are not tested by this graphics test.

### Boundary with Designer

The LLM agent was removed from the demo on 2026-11-09 together with settings, key encryption, and browser forms. Viewing/input, the regular editor, and project saving remain. The separate bridge was removed on 2026-11-10. [The player's optional MCP and Designer's external endpoint](readme_mcp.md) expose different tool catalogs. Native tests `test-graphics`, `test-native-view`, `test-layout-debug`, and `test-base-migration` run without provider requests.
