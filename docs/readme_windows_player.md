# Windows Player on Real LVGL

[Русский](readme_windows_player.ru.md)
Added 2026-10-29 in `examples/windows_player`. This is a standalone MIT application:
the native Windows backend from LVGL 9.6.0, shared codecs, and the existing C++ core.
S3 and its project/filesystem are not used when developing this application.

Since 2026-10-30, `Appearance` and `DemoData` live in `examples/common` and are also used
by the real T-Display-S3. Windows owns the file adapter, menu, and Segoe UI;
on the MCU, those same shared modules receive ROM CBOR and built-in fonts.
See the [320×170 hardware check](reviews/REVIEW_20261030_examples_lilygo-t-display.md).

```text
Project JSON → document-io / project-codec → Project CBOR
Project CBOR → same codecs: validation and canonical compilation
                        ↓
       existing ProjectService → ScreenRuntime → LVGL Win32
                        ↑                     ↑
      application data → DataRegistry → bindings / events
```

JSON remains the editable source. On PC it compiles in memory with
validation against the application's actual catalog. C++ executes CBOR with the same cursor
executor used on the MCU. No second command-tree model, JSON engine, or separate
bindings/events implementation was added. There are no ABI changes.

## Launch

Requires CMake 3.24+, Visual Studio C++ Build Tools with Windows SDK, Node.js, and `npm ci`
at the root. Uses LVGL 9.6.0 and TinyCBOR 0.6.1 sources. Already downloaded
managed dependencies of the demo can be reused as source libraries.
Windows also requires a NaWServer checkout. ESP-IDF and board drivers are not needed.

```powershell
npm ci
npm run player:build
npm run player
npm run player -- '<projects>/interface.json' --watch
npm run player -- '<projects>/interface.cbor'
```

If dependencies are stored separately:

```powershell
./examples/windows_player/build.ps1 -LvglSource '<deps>/lvgl' -TinyCborSource '<deps>/tinycbor' -NaWServerSource '<deps>/NaWServer'
```

Directory structure, dependency sources, launching a single page, and all
options are described in the [example README](../examples/windows_player/README.md).
The build output resides in gitignored `local/windows-player`. The old directory
`local/windows-player-build` is left in place: a previously running player
does not have to be stopped just to build a new version.

## Windows System Overview

Since 2026-10-30, the window can be resized by its border and maximized. The status bar and bottom
menu keep their height, while pages/columns/charts occupy the remaining area via
regular LVGL Grid/Flex, percentages, and FR. Resizing does not recreate pages,
bindings, input fields, or history. Text does not stretch with the window.
The demo's normal minimum is 800×480 client area; longer CPU/GPU lists
scroll only inside their own block. [Acceptance and boundaries](reviews/REVIEW_20261030-2_examples_windows-resize.md).

Windows explicitly uses `ScreenViewport::Display`. Other applications keep
`Declared` by default with design-size checking on load.
Nested pages continue using the previous `fill`. The authored `size`
remains the initial launch/design size; fixed coordinates of an
external project are not automatically reflowed. [Decision](adr/ADR_20261030_core_display-viewport.md).

At normal launch, the demo opens **"System"**: total CPU and per-logical-processor
load, physical memory, GPU, and its dedicated/shared memory are visible together.
These are real host computer metrics. Four new sources `system.cpu`,
`system.cores`, `system.memory`, `system.gpus` are registered by the application;
fields and charts receive data through normal CBOR bindings.

The system overview is grouped into four Flex blocks: **CPU** (overall chart and all
logical processors), **RAM**, **GPU**, and **GPU Memory**. CPU occupies the top
area, while the remaining three blocks share the width of the bottom row. Charts grow with
the window, and GPU memory rows stay compact. Thin borders use
colors from the active scheme. Core sources and the native chart component were not changed for this.

Only Windows SDK APIs are used: PDH, DXGI, and `GlobalMemoryStatusEx`. There are no new
packages or vendor SDKs. A background thread replaces one bounded snapshot once per second;
the UI thread publishes it to the existing `DataRegistry`.
History belongs to the source: 32 samples are retained and appended even when away from the page.
Turning off the demo speed generator does not stop monitoring.

The chart is a small registered component **`demo:history_plot`** in the
example itself; its `series` method takes `{label, history}`. The contract lives beside
the example, is exposed via the standard capabilities catalog, and uses the regular
dispatcher/bindings. The core and editor contain no special monitoring logic.
`-1` in history represents a gap, and a missing metric is displayed as `—`.
The four schemes recolor both text and lines without recreating pages.

CPU measures `% Processor Time`; the value may differ from Processor Utility in
Task Manager. Logical processors are shown, including SMT. For each GPU,
processes on the same physical engine are summed, then the busiest
engine is selected. Dedicated memory is taken for the entire adapter; shared GPU memory is already included
in RAM and is not added to it again. GPU availability depends on the WDDM driver;
when a counter is missing, the demo keeps running and does not substitute zero.

Example bounds: 64 logical processors, four hardware GPUs, 32 samples per
chart. Overall CPU load accounts for all processors; `count` / `displayed`
explicitly indicate list truncation. Up to 32 processors and two GPUs fit without
scrolling; beyond that, only their own region scrolls. Topology is detected at
startup. Period is roughly one second, with no claim of precise time tracing.
The base `demo.json` uses a 32/2 layout; only the built-in demo adapts
to the actual catalog before shared compilation. Opened user
JSON/CBOR projects keep their own markup.

Check: `npm run player:test-system` (about 35 seconds for real history).
Details — [acceptance report](reviews/REVIEW_20261030-3_examples_windows-system.md).

## Color Schemes

The **"Settings"** page is accessible in the bottom menu after "Overview", "Data", and "System".
On the page are four scheme buttons and a
compact showcase of all **12 standard types of the current runtime**: container,
label, button (normal/disabled), bar, slider, arc, line, image,
checkbox, switch, textarea, and dropdown. Everything fits between the
status bar and the bottom menu without scrolling. There is no separate Win32 Settings implementation:
the markup resides in `demo.json` and runs on the same CBOR runtime.

Buttons invoke action `ui.select_scheme`. Source `ui.scheme` publishes
`{id, title}`; bindings update the selection marks and current scheme line.
The system menu and control command use the same selection method. The switch
and button in the mini-example work through the existing `demo.running` / `demo.step`,
while the value and bar are bound to `demo.speed`.

For Cyrillic/Russian labels, resources `ui_14` / `ui_20` / `ui_28` were added: LVGL's built-in
TinyTTF reads Windows' installed Segoe UI. The font file is not copied into Git
or distributed with the application. Montserrat resources are preserved. Color
transitions of the default theme are disabled in the desktop profile so temporary colors
from the previous state do not linger when switching palettes.

![Settings and mini-example](images/windows-settings-cream.png)

[Page check](reviews/REVIEW_20261029-4_examples_windows-settings.md).
[Scheme concept and limitations analysis](reviews/REVIEW_20261029_examples_appearance-schemes.md).

In the application's own menu **"Appearance: Cream" → "Color Scheme"**,
**Light, Cream, Emerald, Dark** are available. The active one is checked; Cream is the default.
This is the first validation of color schemes on Windows. Density, radii, and page layout
are not changed by this switch. The Windows frame and system menu use
OS styling; the scheme applies to the LVGL contents.

Base colors are taken from `UI.TechnicalShell` tokens and stored as data in
`examples/common/appearance/schemes.json`. There is no copied CSS or shell code.
Button text is chosen for contrast against both normal and pressed backgrounds. A `4.5:1`
threshold check is included in tests; font size does not change when switching.

Schemes compile via standard project/style codecs into a CBOR resource catalog.
`Appearance` prepares variants using the existing `StyleRuntime`. The application passes
named `const lv_style_t *` entries in the regular `ProjectService` resource list:
`ui.canvas`, `ui.panel`, `ui.status`, `ui.text`, `ui.muted`, `ui.button`,
`ui.button_pressed`, `ui.button_focus`, `ui.focus_outline`, `ui.button_disabled`, `ui.indicator`,
`ui.track`, `ui.knob`, `ui.arc_track`, `ui.arc_value`.

Pages attach them via standard `global-static:ui.*` references, specifying the LVGL part and
state. The built-in demo already uses these references. Replacing values through
`StyleValue::replace` preserves style addresses; the UI context prevents rendering a
half-updated palette. Pages, cache, current tab, events, and data are preserved.
The core and ABI were not changed for this; the scheme was not deployed to S3.

For an ON switch, `ui.indicator` is explicitly attached to `INDICATOR/CHECKED`:
otherwise the more specific blue style of LVGL's default theme overrides `DEFAULT`.
In the OFF state, indicator transparency is preserved. Buttons separately use
`FOCUS_KEY`, and arcs use `FOCUS_KEY`/`EDITED` so they do not leave an unrelated outline during
keyboard focus. The same roles style the
checkbox, slider, text cursor/selection, line, and image recoloring.
LVGL creates the dropdown popup list separately from the page tree; a small
application theme extension attaches the same resources and Cyrillic font to it.
Standard LVGL handlers are used; no separate widget was added to the core.

An external project must explicitly use these roles. Local properties continue to
override the shared style, `copy`/`merge` continue to create a snapshot, and custom-drawn
colors of native components require separate adaptation. There is no automatic
replacement of similar RGB values.

The selection is stored separately from the project in `%LOCALAPPDATA%/NaCBORUIforLVGL/player.json`.
`--scheme dark` sets the initial scheme; `--settings PATH` changes the settings file,
and `--no-settings` disables saving. In control mode,
`{"op":"scheme","scheme":"emerald"}` invokes the same mechanism as the menu.

Below are captures of real 800×480 LVGL from a hidden process, not a CSS mockup:

| Light | Cream |
| --- | --- |
| ![Light](images/windows-scheme-light.png) | ![Cream](images/windows-scheme-cream.png) |

| Emerald | Dark |
| --- | --- |
| ![Emerald](images/windows-scheme-emerald.png) | ![Dark](images/windows-scheme-dark.png) |

[Schemes check](reviews/REVIEW_20261029-3_examples_windows-schemes.md).

## Opening and Reloading

- `File → Open` / Ctrl+O: open a complete JSON/CBOR project; F5: reload.
- `--watch`: filesystem notifications, short debounce to coalesce
  saves; atomic file replacement by an editor is supported.
- Window size is taken from the startup page's `size`. Windows DPI scales the
  image while preserving LVGL logical dimensions.
- When the resolution changes, a new window is prepared first. Its application receives
  fresh demo data. At the same resolution, the composition reloads while the application
  registry keeps running; the page cache is reset by the normal mechanism.
- A corrupted file or failed root load keeps the previous screen.
  A failed child page shows the standard runtime placeholder with a red cross.
- Errors are indicated in the existing window title bar. Details open
  via `Help → Details`; there are no automatically popping banners or dialogs.
- Source project files are not modified; the application does not try to auto-save them.
  Temporary CBOR files are deleted after loading/exit.

## Data, Bindings, and Events

Sources and actions belong to the Windows application and are registered in the regular
`DataRegistry`. The example includes `demo.speed`, `demo.running`, `demo.clicks`,
`system.clock`, and actions `demo.step` / `demo.reset`. For the interactive showcase,
writable sources `demo.level` (0..100), `demo.checked` (bool),
`demo.choice` (0..2), and `demo.text` (UTF-8 up to 128 bytes; field up to 32 chars) were added.
All writes go through the same `DataRegistry`, with no second state store.
The clock uses Windows time; NTP settings are not changed. Speed is published autonomously via
`publish_cbor` 25 times per second. Pages bind values to a regular arc and
labels; button events invoke registered actions, and the switch
writes a writable source. Navigation and hold/cache policies are handled by
the existing page composition.

`--control` is an optional local adapter for external data and verification:
JSON-lines stdin/stdout, using length + CBOR internally. Commands `publish`, `write`, `invoke`
forward work to the registry. It is not a new network server. Commands are limited to 64 KiB,
queue to 32, and project to 2 MiB. Test `click` sends an LVGL event, while `inspect`
reads state/geometry. The `event` command sends `pressed`, `released`,
`focus`, or `key` directly to LVGL handlers in-process, without OS input injection.
Details and examples are in the README.

Native S3 components do not appear automatically on PC: the application must
register their portable implementation and metadata via `WidgetRegistry`.
Unsupported capabilities are not replaced with a lookalike drawing.

## Difference from Browser Preview

`VirtualScreen.vue` continues to approximate the screen using CSS.
The Windows player runs real LVGL and is therefore suitable for checking
its geometry, states, styles, bindings, and events without reflashing an MCU.
MCU memory, FPS, and hardware drivers are not verified by it.

The Windows application exposes a [persistent HTTP API for the same MCP](readme_windows_api.md).
`npm run player` enables the loopback API; JSON/CBOR can also be opened as a file with
`--watch`. Preview/save/show use the shared C++ `ProjectService`.
The built editor and its WebSocket work from the same NaWServer origin. JSON/API
require the standard launcher and an installed Node.js; no standalone Node runtime is bundled.

`npm run player:test` uses only **hidden** Win32 windows. The check does not
activate them and does not send mouse/keyboard input; menu state and colors are read
in-process. The `snapshot` command with `path` saves a BMP via `lv_snapshot_take`.
Test captures reside in gitignored `local/windows-schemes`. For other automation
runs, `--hidden` is available.

Verified: four palettes, switch and checkbox ON/OFF, slider writes,
text entry/deletion, dropdown selection, cursor, and separate popup window.
Captures `settings-<scheme>-on.bmp` and `settings-<scheme>-popup.bmp` record these
states. The check covers the 12 types of our contract, not the entire LVGL catalog.

Checks and their boundaries: [initial player](reviews/REVIEW_20261029-2_examples_windows-player.md),
[four schemes](reviews/REVIEW_20261029-3_examples_windows-schemes.md).

## Data Catalog and Optional History, 2026-11-07

The new shipped example `examples/windows_player/registry-demo.json` uses
the same C++ `DataRegistry`, `DataHistory`, `ScreenRuntime`, and codecs as other applications.
Launch with history enabled:

```powershell
npm run player -- examples/windows_player/registry-demo.json --schemes examples/windows_player/registry-schemes.json --no-settings
npm run player:test-catalog
```

History samples `demo.level` every 200 ms into 32 slots; mean and chart are normal
bindings, and the switch writes `demo.history_enabled` via a real LVGL callback.
Once disabled, rings are freed; re-enabling starts a fresh history.
To exclude the module from the Windows build:

```powershell
cmake -S examples/windows_player -B local/windows-no-history `
  -DLVGL_SOURCE_DIR=local/deps/lvgl -DTINYCBOR_SOURCE_DIR=local/deps/tinycbor `
  -DLVGL_CBOR_HISTORY=OFF
cmake --build local/windows-no-history --config Release --parallel 8
node examples/windows_player/test-catalog.mjs local/windows-no-history/Release/nacborui_player.exe --expect-history-off
```

Sources from the new sampler are absent when OFF; the older `SystemMetrics` keeps its own
history and does not depend on this flag. Full `registry-demo` requires ON; the basic demo
with events/fields remains functional without `DataHistory`.

`test-catalog.mjs` exercises hidden LVGL over the NaWServer HTTP API.
The [player built-in MCP](readme_windows_native_mcp.md) has a separate
test suite.
Verified: JSON/CBOR, groups/fields/byte budgets, dynamic registration and `catalogRevision`
conflict, control writes, mean, gaps, and history release, as well as real
chart pixels. This is an end-to-end host check, not hardware acceptance.
API description: [data registry](readme_data_catalog.md).

Three new variants, the authored catalog, and modifying the design via MCP are described in the [schemes and style stack guide](readme_appearance.md). For `registry-demo`, use `--schemes examples/windows_player/registry-schemes.json`; without this flag, the older default catalog is loaded.

## CPU/GPU Detection in the System Demo, 2026-11-08

The source `demo.json` contains a neutral system page without a hardcoded
number of cores or GPUs. Before the shared JSON→CBOR compiler, the launcher expands this
page according to the actual sizes of the `system.cores` and `system.gpus` arrays declared by
the Windows application. Projects without a system screen and user projects are
not automatically augmented with system components.

The logical processor count comes from Windows, adapter models/capacities from DXGI,
and metrics from PDH and `GlobalMemoryStatusEx`. Names and values are not hardcoded in JSON markup.
Different DXGI adapters can share the same model name: they must not be merged by name.
If a detected adapter lacks a PDH counter, its value stays `—` and its history has
gaps; real zero load remains distinguishable from missing data.
The DXGI adapter list must not be interpreted as a guaranteed count of physical cards.
Limits remain 64 logical processors and 4 adapters; topology changes
require a restart. The chart demo does not depend on this system overview.

## Component Tree Diagnostics

In the "Appearance → Component Borders and Depth" menu, standard styles are enabled:
a 1 px outline and transparent 16×16 A1 tiles showing depth digits 0–9. The same flag is accessible
through the existing MCP action `ui.layout_debug`. [Mode design and layout-invariance check](readme_layout_debug.md).
