# Screens, Preview, and MCU Runtime

[Русский](readme_screen_model.ru.md)
Phase 1 design note, 2026-10-22. The [Screen and Component Runtime MVP](readme_screen_runtime.md) was implemented after it: that document describes the active numeric wire contract, load/mount, boundaries, and checks. Below, the editor structure and evolution proposals are preserved; the "Proposed MCU Runtime" section does not supersede the current specification. This sketch preceded the implementation of [bindings and events](readme_bindings.md). In Phase 1, `LV_USE_OBJ_PROPERTY_NAME` was disabled and the build was not yet ported to a physical board.

## Workspace Window

In `INFO`, the standalone `DeviceTasks.vue` sits on the right. In "Component · styles" and the single-screen editor, `PreviewPanel.vue` sits on the right; a vertical splitter adjusts the width of the editor and the preview. `VirtualScreen.vue` is independent of tasks, WS, and storage: it receives pixel width/height, the document, grid step, zoom, and selected ID; it emits object selection. `ResizeObserver` recalculates automatic zoom along both container axes. Manual zoom keeps the actual document size and adds scrolling. The grid is an editor overlay above the image, not padding and not an LVGL element.

A single component uses the current own properties of the named style. The type and sample text apply only to the preview: the existing MCU demo still works with its own Label. Unknown contents of `copy`/`merge` on the device are not reconstructed by the browser. The top-level "Screens" item opens a dedicated document management page (`ScreenManager.vue`), while child menu items open the editor for a specific screen. The menu width does not change. On that page, you can add a blank standard screen or an example, rename inline, create an independent copy, search by name/ID, delete, and open the editor. Views can be switched between: compact table, rows with a preview of each screen, and panels with simultaneous thumbnails. The selected view is saved in `lvgl-cbor-screen-list-view`; preview rows are the default. There is no preview sidebar on this page. `ScreenThumbnail.vue` reuses the shared `VirtualScreen.vue` with smaller margins and without the zoom label; clicking a thumbnail opens the editor. CSS previews are approximate and do not execute LVGL. Operations on the list page do not trigger auto-apply on the MCU. The single-screen editor includes the tree, adding/deleting/reordering children, selection in the tree or on screen, class parameters, styles, and JSON import/export. Screen deletion supports undo; the last screen remains. Node deletion currently modifies the local document immediately—before major experiments you can export JSON.

Screen dimensions and contents are stored under `lvgl-cbor-screens-draft-1`. Grid, zoom, and single-sample screen size settings are stored under `lvgl-cbor-preview`. The owner's style in `lvgl-cbor-style-doc` stays separate. Grid and zoom are not included in the JSON sent to the MCU. When switching modes, the tree is not sent over the old style channel.

In the single-screen preview panel, the "Show hidden · 25%" toggle enables displaying objects with the `HIDDEN` flag (including `common.add_flags`). By default they are hidden. When enabled, it dims the hidden branch to 25% of its original opacity; nested `HIDDEN` nodes do not compound this dimming repeatedly. Hidden objects remain selectable; when shown in Flex/Grid they occupy space. The setting is stored per screen ID in `lvgl-cbor-screen-preview-settings` and also applies to its thumbnails. The screen document, JSON/CBOR, and the `HIDDEN` flag for the device are not modified.

## Why Not a Single Map of "All CSS Parameters"

| Set | Example | Role in the description |
|---|---|---|
| Style | `width`, `border`, `outline`, `shadow`, Flex/Grid | Appearance and geometry with part/state selection |
| Widget parameters | `Label.text`, `Slider.value`, `Line.points` | Class-specific data; not inherited like styles |
| Behavior | `HIDDEN`, `SCROLLABLE`, `IGNORE_LAYOUT` | Object flags, input and layout control |
| States | `CHECKED`, `DISABLED`, `PRESSED` | Appearance selection and input logic; some states are managed by the input device |
| Tree and commands | `parent`, child order, deletion, screen load | Ownership, draw order, and lifecycle |
| Events and actions | `CLICKED` → application action | Symbolic reference to a pre-exposed application capability |
| Bindings | pressure → `Label.text` | Subscriptions and data transformation; separate mechanism |
| Resources | font, image, Grid tracks, transition | Typed data with explicit lifetime |
| Hardware environment | display, indev, driver, LVGL tick | Provided by firmware; not created by an arbitrary screen |

LVGL does have a [Widget Property API](https://lvgl.io/docs/open/common-widget-features/obj_property): `lv_obj_set_property`, `lv_obj_get_property`, batch setting, and name lookup with `LV_USE_OBJ_PROPERTY_NAME`. It is enabled via `LV_USE_OBJ_PROPERTY`, does not cover the entire C API, and includes read-only properties. Having this API reduces the number of custom adapters, but does not solve ownership of strings/arrays, composite calls, object creation, or subscriptions. We do not make LVGL's internal Property IDs our cross-version ABI. A detailed [HTML catalog](widget_api_lvgl_9_6.html) was generated from pinned 9.6.0 sources; it shows the real setters/getters and C signatures.

## Minimal JSON Shape

Exact example: [example.screen.json](../contracts/screens/example.screen.json). Formal structure: [screen-draft-1.schema.json](../contracts/screens/screen-draft-1.schema.json). Generator: `node tools/build_screen_schema.mjs`.

```json
{
  "format": "lvgl-screen-draft-1",
  "id": "dashboard",
  "name": "Dashboard",
  "size": { "width": 800, "height": 480 },
  "styles": {
    "caption": { "props": { "text_color": "#ffffff" } }
  },
  "root": {
    "id": "root",
    "type": "obj",
    "style": {
      "layout": "LV_LAYOUT_FLEX",
      "flex_flow": "LV_FLEX_FLOW_COLUMN",
      "pad_all": 16,
      "pad_row": 8
    },
    "children": [
      {
        "id": "pressure",
        "type": "label",
        "props": { "text": "--" },
        "styles": [{ "ref": "screen:caption", "part": "MAIN", "state": [] }],
        "style": { "width": { "pct": 100 }, "height": "content" }
      }
    ]
  }
}
```

One file describes one screen. The editor catalog is a list of such documents; the future startup screen is chosen by the application/project, not by an embedded document. The human-readable name can be changed independently of `id`. Node IDs are unique within a screen and remain symbolic UTF-8 strings. The tree is nested, so there is no second `parent` field risking contradiction. The order of the `children` array defines creation order and base z-order. The root is an `obj` without a parent; its size is set by `size`, not `node.style.width`/`height`. Resolution changes should later be coordinated with the physical display: creating a screen does not by itself reconfigure the LCD.

`style` is shorthand for own `MAIN`/`DEFAULT` properties. `styles` is an ordered attachment of shared styles by reference; it is not a merge. `styleRules` are own styles for other parts/states, e.g. `{ "part":"INDICATOR", "state":[], "props":{...} }`. The initial browser approximation shows `MAIN`/`DEFAULT`, while other widget parts remain neutral; the contents of imported rules are preserved. Unknown/global references are not resolved by the browser and must be indicated as a limitation rather than substituted with a canned style.

In the draft, `styles` definitions contain only `props`. For the next expansion, use the already adopted `copy` → ordered `merge` → own `props` semantics of the existing named style, without introducing new ownership scopes. External `global:name` references will be provided by the application. Adding `copy`/`merge` fields will require extending the schema and validator; it is not implemented by this editor.

`props` is typed per class. First set: `obj`, `label`, `button`, `bar`, `slider`, `arc`, `line`, `image`, `checkbox`, `switch`, `textarea`, `dropdown`. A shared `text` field does not mean every C class has a text setter: for `Button`, it is an authoring convenience that the future compiler expands into a child `Label`. That helper child gets an internal handle rather than a public ID and cannot shadow an author node. For full control, you can explicitly create a `Label` inside the `Button`. `min`/`max` are passed to the range adapter before `value`; animation during load is turned off. `checked` on `Switch`/`Checkbox` compiles into the `CHECKED` state rather than a second independent copy of state.

`flags` is a map of explicit enables/disables relative to class defaults. An omitted flag differs from `false`. Do not place `lv_obj_t*` addresses, callbacks, `user_data`, or driver contents into the document.

## Dimensions and Grid

A number means pixels. `{ "pct": 100 }` is a percentage of the parent area according to LVGL rules. `"content"` is `LV_SIZE_CONTENT`. Do not store the bit representation of `LV_PCT()` or internal numeric sentinels in JSON. Supported forms in browser size fields: `120`, `100%`, `content`. On the MCU, these forms compile to LVGL values with per-property validity checks.

For Grid, property names stay LVGL names, but pointers are replaced by data:

```json
{
  "layout": "LV_LAYOUT_GRID",
  "grid_column_dsc_array": [120, { "fr": 1 }, { "fr": 2 }],
  "grid_row_dsc_array": ["content", { "fr": 1 }],
  "grid_cell_column_pos": 0,
  "grid_cell_column_span": 2,
  "grid_cell_x_align": "LV_GRID_ALIGN_STRETCH"
}
```

`grid_cell_*` parameters are set on the child; track arrays are set on the parent. The MCU allocates stable `int32` arrays and appends `LV_GRID_TEMPLATE_LAST`. They live until all objects/styles using them are deleted. `FR` and `content` are translated via `LV_GRID_FR`/`LV_GRID_CONTENT`. The browser maps them to CSS Grid. Columns/rows are 0-based in JSON and 1-based in CSS. Flex wrap, grow, and alignment are translated to CSS Flexbox, while CSS shrink is disabled—an important difference from browser defaults.

`layout` in a screen document uses a symbolic name `LV_LAYOUT_NONE`/`FLEX`/`GRID`. A future `custom:radial` should be resolved by the application to the ID obtained in that run from `lv_layout_create()`. The document does not carry the callback itself. Numeric runtime IDs are unstable and must not be pinned in screen files. The old shared-style editor currently keeps the previous numeric layout for compatibility with its firmware.

## Proposed MCU Runtime

This is an implementation plan, not a description of already existing C++ functions.

1. **Capabilities.** The application publishes the schema version, shared ABI/hash, available classes, properties/operations, resources, layout names, and limits. Having a method in the shared HTML catalog does not mean it is compiled into the board. Negotiate object/depth/string/array/style and byte limits before loading. Current packet limits and 8 styles per scope apply to the old testbed and cannot automatically be applied to a whole screen.
2. **Decoding and validation without modifying the active screen.** JSON on PC → CBOR. Screen/node/application field names remain UTF-8. Styles can compile to the already pinned shared opcodes; other families receive their own versioned rules only after approval. Unbounded "call C function by name" must not be used.
3. **Intermediate plan.** Validate IDs, classes, links, types, ranges, part/state, resources, style references, `Slider`/`Arc` ranges, and array lengths. Errors report JSON path, node ID, and reason. Creation runs in the UI task; LVGL locking/context are coordinated with the application.
4. **Staging.** Create a new root screen outside the active tree. Build screen styles and resources; create objects parent → children via a fixed factory table; record ID → `lv_obj_t*`. Apply parameters in a defined order, then styles/selectors and flags. Trigger layout update after tree creation. On any failure, delete staging and free its resources; the old screen remains.
5. **Commit.** After successful preparation, load the screen; confirm document revision/hash. Transition animations and deleting the old screen require separate completion handling: its styles cannot be freed at the start of an animation. If memory is insufficient for two trees, return a budget error or use an explicitly selected destructive load; do not promise atomicity without double trees.
6. **Editor updates.** First, full document replacement. Then add bounded patches by node ID and revision: latest value queued, one request in flight, confirmation of applied revision and actual bounds. Structure, resource, and parameter patches do not have to share transactionality. The UI must not mistake an old ACK for confirmation of the new state.
7. **Unload.** First detach callbacks/subscriptions and cancel pending actions, delete objects, then free screen `lv_style_t`, strings/arrays/resources. The stable address of a named style is preserved when replaced. Global styles and resources belong to the application and are not freed by the screen.

Ownership: CBOR can be freed after creation only if everything retained is copied or has an independent owner. `lv_label_set_text` copies text, while `_static` variants, option/point/track tables, and resource pointers may require long lifetimes. Do not generalize a single memory contract across all setters. Mark copy/borrow and deletion order for each adapter. Memory allocations and peak heap must be measured on a real screen; no numerical savings are promised yet.

Practical C++ layer: `ScreenRuntime` stores root, ID map, string/array arena, stable screen-style slots, and subscription list. `WidgetAdapter` knows the factory, typed property setters, their order, and ownership. The generic Property API can be used for some data, and explicit adapters for composite methods. Native code can look up an object by ID and manipulate it; the next declarative replacement of those fields will overwrite such changes.

## Events, Bindings, and Reusable Components

In the initial sketch, bindings and events were absent from the JSON schema. The first MVP allowed only an empty `bindings:[]`. The current format is described in the [bindings and events guide](readme_bindings.md). No binding language is frozen prematurely. The next layer must not interfere with loading a plain static tree. An event will link an `LV_EVENT_*` symbol to an allowed application action symbol and typed arguments; arbitrary C/JS is not executed. Repeated clicks and application rejections need an explicit policy.

Bindings build on the [agreed working model](readme_bindings.md): a named registry, dependencies, and demand; persistent subscriptions survive screen switches, while screen-scoped ones are removed on destruction. An unknown value is displayed as `--`, not zero. The UI task discards updates from a previous screen generation. First basic example: pressure from the registry → `Label.text` with formatting and a missing value. Do not replace basic bindings with a single insufficient `where` equality check, and do not introduce a full scripting language without a separate decision.

Reusable component templates logically expand on PC into a normal tree before transmission to the MCU. That keeps the runtime simple while the server/browser handles namespaces, parameters, and repetition. If on-MCU template instantiation is ever needed, that will be a separate capability and schema version, not a hidden requirement for the first loader.

## Browser Approximation Boundaries and Next Checks

CSS currently shows pixel/percentage sizes and constraints, padding/margin, positions and main alignments, Flex/Grid, background and simple gradients, border/outline with distinct width/color/opa, shadow and drop_shadow, text, basic transforms, and samples of the 12 classes. Not implemented: exact LVGL themes/fonts, all parts and states, complex gradients and masks, real input/inertia, animations, callbacks/bindings, or custom layouts. An image by symbolic name is shown as a placeholder until resource rendering is added; `data:image` and `blob` can be previewed locally. The panel lists explicitly specified unsupported style keys.

CSS and native LVGL must be compared on identical benchmarks: padding+border+min/max; wrap+grow; Grid px/content/FR+spans; long multiline text; overflow; transform; part/state. Then measure MCU staging/commit/unload, out-of-memory failure, repeated replacements, and late events. Browser builds and unit tests do not verify physical LCD rendering.
