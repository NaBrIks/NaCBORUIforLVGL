# Named native components

[Русский](readme_native_components.ru.md)

The ESP32-S3 example of NaCBORUIforLVGL registers three sample components. The executor, registry, PC catalog, and browser forms remain independent modules.

| Name / Type ID | Implementation | Local methods |
|---|---|---|
| `lab:signal` / 256 | Lamp and STOP/RUN/WARN/FAULT state | 256 `title`: text; 257 `state`: int32, choices 0…3 |
| `lab:speedometer` / 259 | Custom LVGL Draw graphics: 61 ticks, labels, colored zones, triangular needle, and digital readout | 256 `title`; 257 `range`: `[int32,int32]`; 258 `reading`: `[int32,text]`; 259 `redline`: int32 |
| `lab:radar` / 260 | Custom polar sweep, rotating beam, trail, and fading target blips; own timer | 256 `title`; 257 `running`: bool; 258 `targets`: array 0…8 `[text,azimuth,range%,signal%]`; 259 `sweep`: 0…359; 260 `range`: km |

Type numbers and local method numbers live in separate namespaces. Method ID 256 appearing in multiple handlers is valid. ABIs of the samples: `signal-1`, `speedometer-1`, `radar-1`. The initial composite panels `lab:reservoir` / 257 and `lab:process` / 258 were replaced after owner clarification: complexity belongs in custom graphics. Their IDs were not reused.

## Board catalog and editor

`GET /api/capabilities` publishes `extensions`: `id`, `name`, `abi`, `contract`. Each method includes `alias`, `opcode`, and `parameters`. That suffices to invoke a simple method. For a composite argument, a parameter shape such as an array of tuples is required. Ranges, choices, and setter order are used by the PC compiler; they do not become dispatch tables on the MCU.

The catalog adds `title`, `description`, `defaults`, and `preview: {width,height}`. Those define the initial frame box and initial arguments upon insertion. The dimensions do not promise emulation of internal LVGL layout. The editor does not draw the internals of a native component: it renders a labeled frame. Common dimensions, position, styles, and flags of the root object remain available as usual. Examples are sized for those initial dimensions; making the box too small may clip internal content.

In the screen editor, pick the component from the shared list above the tree and press `＋`. All standard and native types share the same insertion mechanism. Properties of the selected instance show the name, argument type, and numeric ID of each method. Numbers, strings, booleans, tuples, and arrays use ordinary input fields. An invalid composite value reports next to the field without overwriting the document. `×` removes a setter from the description, leaving the factory's initial state.

The catalog of the last connected board is cached in the browser to restore user drafts across reloads. Offline mode is clearly marked. Screens referencing an unavailable native type remain saved as unverified drafts without discarding other screens. Applying to the MCU requires live device capabilities; a stale catalog does not certify compatibility. To import JSON/CBOR with previously unknown native types, connect the matching board first. The catalog is not embedded into screen files.

## Code and extension

- `examples/s3_style_lab/main/native_widgets/catalog.json` — single source of metadata. `tools/native_widget_catalog.mjs` generates a compact C++ registration header.
- `signal.hpp`, `speedometer.hpp`, `radar.hpp` — factories, per-instance state, and direct switch handlers; `drawing.hpp` — shared LVGL Draw primitives. The needle, ticks, beam, and grid are not built from child standard widgets.
- `registry.cpp` / `registry.hpp` — connects the module to the application's `WidgetRegistry`. `-DLVGL_CBOR_DEMO_NATIVE_WIDGETS=0` completely excludes the implementations and their catalog from firmware while keeping the shared registry.
- `packages/screen-codec/parameter-schema.js` — shared PC adapters and validators. Supported shape subset: scalars, tuples, and arrays up to 32 elements, nesting depth up to 4. Free-form objects and expressions were not added.
- `frontend/src/modules/native-widgets/` — generic argument forms and offline catalog. The names of the three examples are not hardcoded into browser logic.

On creation, the executor selects the factory/handler once. Simple methods use `invoke_widget`; composite `radar::targets` reads the array of nested tuples directly and exits via `cbor_value_leave_container`, leaving the cursor right after the single argument. No JSON catalog is parsed by the executor. Radar updates the sweep angle via its own LVGL timer every 100 ms; `running=false` pauses the timer. The timer is deleted together with the instance.

Internal LVGL objects belong to the component root; state is freed on `LV_EVENT_DELETE`. References to arguments never outlive their owner. The screen node limit counts nodes in the description, not internal objects created by arbitrary native code; a factory's internal budget remains the application's responsibility.

Runtime `add`/`remove` registration is preserved. `revision()` allows the application to republish capabilities after changes in the UI context. HTTP reads an immutable snapshot via `shared_ptr`; live instances retain their registration after `remove`. Examples register at startup; no HTTP loader for native machine code was introduced.

Screen fixture example: `examples/native_widget/demo-screen.mjs`. `node tools/native_widget_fixtures.mjs` generates ready-to-import `local/native-widget-fixtures/demo.json` and `demo.cbor`.

## Generic polygon button control

Optional `examples/common/polygon_button` registers `ui:polygon_button`. It contains no remote directions, key IDs, or application actions. The `points` method accepts 3–128 points with coordinates `0–1000`, scaled to the object's size. The contour is stored in Project JSON/CBOR and edited through normal MCP/catalog paths. The shared codec and editor coordinate form honor min/max and cardinality from any `points` method's metadata without checking the component name.

One contour feeds both LVGL Vector API rendering and `LV_EVENT_HIT_TEST` with `LV_OBJ_FLAG_ADV_HITTEST`. Fill and hit-test use the even-odd rule; outer corners and holes do not belong to the button. Remaining events, focus, and states inherit from `lv_button_class`. Focus outline draws along the same contour and does not enlarge the hit area; `outline_pad` does not offset the path. Child objects are not clipped to the polygon. Complex corner rounding is represented via path points; this is not a loader for arbitrary executable code.

## Colors of S3 native instruments

`lab:radar`, `lab:speedometer`, and `lab:signal` use ordinary LVGL parts. From the editor you can set properties via `styleRules` or bind a named style via `styles` targeting the appropriate `part`. Scheme roles apply automatically to existing instances. Properties omitted from a role keep the widget's initial appearance.

| Part | Scheme role | Radar | Speedometer | Signal |
|---|---|---|---|---|
| MAIN | `inst_main` | housing background and border, active target `text_color`, rings `arc_color`, grid ray `line_color` | housing background and border, digit `text_color`, scale `arc_color`, major tick `line_color` | background and border |
| ITEMS | `inst_items` | field `bg_color`, title/compass/old-target `text_color` | hub `bg_color`, minor tick `line_color`, title and unit `text_color` | title and STOP `text_color`, STOP dot `bg_color` |
| INDICATOR | `inst_value` | beam and trail `line_color`, dot `bg_color`, echo `arc_color`, status line `text_color` | needle `line_color`, normal zone `arc_color` | dot `bg_color` and RUN `text_color` |
| SELECTED | `inst_warn` | | warning zone `arc_color`, readout `text_color` inside warning zone | dot `bg_color` and WARN `text_color` |
| KNOB | `inst_fault` | center `bg_color` | hub center `bg_color` | dot `bg_color` and FAULT `text_color` |

For example, document `theme.night.inst_value` can contain `{"scope":"global","name":"theme.night.inst_value","attach":false,"props":{"line_color":"#c21828","arc_color":"#c21828","bg_color":"#c21828","text_color":"#c21828"}}`. Save it alongside the other scheme roles, refresh the displayed project, and reselect the scheme. Via existing Designer MCP, call `get_device` with `{"section":"widgets","name":"lab:radar"}`. For speedometer specify `lab:speedometer`, for signal `lab:signal`. In the widget list, `hasAppearance: true` indicates availability of the appearance guide.

`appearance.purpose` describes what the instrument shows, and `appearance.guidance` states which elements must stay visually distinct by color. For example, the radar grid provides orientation while blips and the beam carry live information. On the speedometer, the readout, needle, and redline zone are primary. On the signal indicator, color reinforces the STOP, RUN, WARN, or FAULT label.

Each `appearance.elements` row carries `element`, `part` (LVGL part), `property`, `schemeRole`, and `defaultColor` (stock RGB color before scheme or instance overrides). One `part` + `property` pair can drive multiple elements at once. For instance, speedometer `MAIN.text_color` sets both scale numerals and the normal digital readout. Data for this reference comes from the device widget catalog via `/api/capabilities`.

For S3 instruments, `theme: "none"` strips LVGL system theme styles. Factory instrument styles and attached scheme roles remain available.

Verification on 7″ S3 on 2026-11-12. A temporary project with all three instruments rendered scheme-assigned colors on housing, radar field, beam, arcs, and warning zone in an LVF2 capture. A follow-up frame capture to compare the base palette interrupted on transport. Afterwards the device again showed the saved Radar in the Night scheme with its project revision intact.

Reference verification on 7″ S3 on 2026-11-12. Via existing Designer MCP, all 35 rows were retrieved (radar 12, speedometer 13, signal 10). Each response stayed within the standard 4096-byte limit. The saved project kept its revision, and the Trip page open before restart was restored by a normal event.

### Verification of the saved Night scheme on S3

On the saved project, selecting Night switched ordinary UI elements. Radar, speedometer, and signal kept factory colors because the project lacked `theme.night.inst_*` documents. Five global instrument roles were added via Designer MCP using the Night palette already in the project. All roles were read back from persistent storage.

After refreshing the display, the Night button in Setup activated the scheme. `800 × 480` frames from LVGL confirmed all three instruments switched to the red palette and back to their previous colors in Dark. Yellow demo-mode captions belong to page markup and use local colors.

If a full save call drops mid-way, inspect the stored role set before writing again. If necessary, use `write_project_document` for individual global styles against the current revision, then call `refresh_project_display` once and reselect the scheme.
