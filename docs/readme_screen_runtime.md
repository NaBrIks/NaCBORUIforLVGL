> Update 2026-10-22: the dispatcher and wire contract below have been replaced by [ABI v2](readme_fast_executor.md). The current tables contain only pointers keyed by signature; semantics and ordering are verified on PC. The descriptions of the earlier descriptors, MCU checks, `screen_layout.cpp`, and v1 compatibility below are implementation history. Style/instance lifetimes remain unchanged.

Current screen design: ABI v3, nested command stream with handler selection at creation time. See [cursor executor](readme_fast_executor.md). Descriptions of earlier wire maps below refer to the previous ABI; style keeps ABI v2.
> Implementation clarification 2026-10-22: [firmware capabilities, StyleService, deletion/cache, and JSON ↔ CBOR](readme_runtime_services.md). `ScreenRuntime` and `StyleRuntime` can share a single service. External `DELETE` frees the plan after child objects. The new wire packet preserves `title` and the `caption` label; fingerprints were updated without renumbering operations.

# Screen and Component Runtime: First MVP

[Русский](readme_screen_runtime.ru.md)
Date: 2026-10-22. Implemented the C++ runtime on LVGL 9.6/TinyCBOR, JSON → CBOR compiler, testbed transport, and examples. After separate owner approval, the firmware was flashed to S3; screen loading and switching of all 12 component kinds were verified over real WS. Results and hardware check boundaries are in the [report](reviews/REVIEW_20261022-2_web_editor-component-hardware.md).

## Adopted Boundaries

- `LV_USE_OBJ_PROPERTY_NAME=0`. Setter lookup by name, Property API name tables, and `lv_obj_property_get_id()` are not used. The generic Property API is also completely disabled: `LV_USE_OBJ_PROPERTY=0`.
- Human-readable type/parameter names remain on PC. In CBOR, widget types and operations are numeric; separate tables for `common`, `Label`, `Bar`, `Slider`, and the other classes have their own signature and method numbers. Screen/node IDs, resource names, and application data remain symbolic UTF-8 strings.
- Bindings and events connect through the application-owned `DataRegistry`; without it, non-empty rules are rejected. `bindings_version:1` versions that block separately from the v3 command stream. Schemas, lifecycle, deferred actions, and editor capabilities are described in the [bindings guide](readme_bindings.md).
- Regular tree nesting is up to 12 levels and 128 declared objects per instance. Repetition templates can be expanded on PC; a compiled CBOR description can be instantiated multiple times independently via `mount()`.

## Where to Start Reading the Code

| File | Responsibility |
|---|---|
| `include/lvgl_cbor/screen_runtime.hpp` | Public `load`/`mount`/`unload`/`root`/`find`, limits, and reply |
| `src/screen_runtime.cpp` | Independent instance, staging, switching, and deletion of previous tree |
| `src/screen_decode.cpp` | Validation of CBOR structure, IDs, styles, resources, and plan preparation without creating objects |
| `src/screen_layout.cpp` | Validation of Grid tracks and cell bounds before calling LVGL layout |
| `src/widget_dispatch.cpp` | Argument validation, setter ordering, tree creation, and special ownership of `points` |
| `src/widget_methods.inc` | Generated wrappers and function tables; do not edit manually |
| `src/style_dispatch.cpp` | Shared style ABI handler used by the earlier `StyleRuntime` and the new runtime |
| `src/screen_internal.hpp` | Internal plan: objects, calls, instance-owned strings/styles/arrays |
| `src/cbor_reader.hpp` | Shared small CBOR validators, including nesting limit |
| `contracts/screen-api-v1.json` | Human-readable catalog of factories, signatures, operations, ordering, and limits |
| `contracts/screen-abi-v1.lock.json` | Pinned number assignments; old entries are never reassigned |
| `tools/screen_contract.mjs` | C++/JS code generation from the catalog |
| `packages/screen-codec/index.js` | Compilation of source JSON into numeric operations, units, and selectors |
| `examples/s3_style_lab/main/screen_endpoint.cpp` | WS queue; runtime calls executed only in the UI task |

MVP scope: 12 factories, 32 common-object and widget operations, plus the existing shared-style family. Not the entire LVGL HTML catalog is automatically permitted: pointers, composite calls, and parameter lifetimes require a deliberate adapter.

## Two Ways to Instantiate

```cpp
const lvgl_cbor::Resource resources[] = {
    {"montserrat_20", "const lv_font_t *", &lv_font_montserrat_20}
};
lvgl_cbor::ScreenRuntime screen(resources, 1);
lvgl_cbor::ScreenReply reply;
screen.load(packet, packet_size, reply);  // standalone screen, activated on success

lvgl_cbor::ScreenRuntime left(resources, 1), right(resources, 1);
left.mount(component_packet, component_size, left_parent, reply);
right.mount(component_packet, component_size, right_parent, reply);
auto *left_label = left.find("caption");
auto *right_label = right.find("caption"); // same ID, different object and owner
```

`load()` requires an `obj` root and a size matching the default display resolution. A screen document does not reconfigure the LCD. `mount()` creates the root inside the passed object and applies the component's size from the document; the active screen is not switched. One runtime owns one current instance: a subsequent call replaces it. Two copies require two owners. Their roots can be nested inside any other container, including one created by another runtime.

IDs are unique within an instance. There is no shared mutable ID map or static temporary decoder buffer. All calls, including destruction, run in the coordinated LVGL UI context. LVGL itself is not turned into a thread-safe library.

Reentrancy is verified by a real nested call: `LV_EVENT_CHILD_CREATED` of the first component calls `mount` on the second owner. Replacing the same busy owner returns `runtime_busy`; `unload` during its own operation is not executed. An owner must not be destroyed from its own callback. This is an explicit MVP boundary rather than silent overwriting of shared state.

`find()` does not promise an eternal pointer. After replacement, the old object is deleted; query it again. If the application deletes a node/parent externally, the `DELETE` callback clears the corresponding handles; deleting an external parent does not leave a live map of destroyed objects. Plan memory is freed on `unload`/replacement/owner destructor. When an active standalone screen is deleted, the runtime restores the previous live screen; if that screen has already been destroyed, an empty screen owned by the LVGL display is created.

## Bulk Operations and Exceptions

An operation is encoded as `(signature_id << 8) | method_index` within the selected family. The class type selects the widget family, while the `common` field selects the common object family. Method/signature numbers of different families are independent. Existing operations are not re-sorted when new ones are added. A retired method leaves an empty slot and returns an error.

Regular setters are generated by type: integer, boolean, text, resource. The C++ compiler verifies the real LVGL call. CBOR map order does not dictate execution order: methods have a `phase`. For example, `range` is applied before `value`, `options` before `selected`, `max_length`/`one_line` before `Textarea` text. The document specifies final state rather than an arbitrary imperative call sequence.

Special cases currently handled:

| Case | Solution |
|---|---|
| `min`/`max` | Single range call; `min <= max` validation, separate phase |
| `Bar`/`Slider` `value` | `LV_ANIM_OFF` argument fixed by adapter; not passed as an extra field |
| `Line.points` | Typed points array stored in the plan; LVGL borrows its address |
| Grid descriptors | px/content/FR arrays compiled, copied to storage, and terminated |
| Percentage / `content` | JSON stores semantics; PC translates to pinned LVGL 9.6 encoding |
| `Button.text` | Expanded on PC into a child `Label` with an unused internal ID |
| `Switch`/`Checkbox` `checked` | Translated to the `CHECKED` state of the common family |
| `Image.src` / font / other pointers | Symbolic typed application resource, not a numeric address from the packet |

Adding a new regular setter appends it to the end of the corresponding class catalog, followed by regenerating tables and tests. Exceptions receive a small adapter rather than an arbitrary C call by string. Existing style opcodes/hash did not change. Screen ABI has its own hash; the testbed and browser compare both contracts.

## Memory and Failure

First, the entire packet is validated and typed calls and styles are prepared. Only then is the new tree created. A semantic error leaves the previous active screen untouched. Setter strings belong to the plan until it is deleted; normal LVGL text setters additionally copy text. `Points` and Grid tracks do not reference the input packet. The passed CBOR buffer can be freed once `load`/`mount` returns.

During replacement, the new tree is prepared first, then activated, after which the old one is deleted. Objects are destroyed before their `lv_style_t` and borrowed arrays. Two versions of the tree may exist simultaneously, so peak memory exceeds the size of a single screen. Budgets are not a guarantee against `malloc` failure: an unrecoverable OOM inside LVGL/STL under assert/abort configuration has not yet been converted into a transactional error. Rejection on invalid data and limits is verified; OOM fault injection has not been performed.

Core limits: 32 KiB CBOR, 128 nodes, 12 levels, 256 styles, 16 KiB widget text, 4096 stored numeric elements for tracks/points. The testbed's specific WS limit is **3584 bytes**, independent of the larger core budget. Moving to a larger document requires a different transport/framing rather than silent truncation.

Grid MVP requires own row and column arrays and checks pos/span against the parent. Subgrid and changing Grid structure via state styles are currently rejected. Custom layout functions, screen transition animations, patches, and arbitrary callbacks from JSON are not supported. Registered sources and actions follow the separate [bindings and events rules](readme_bindings.md).

## Ready-Made Screens

| JSON | Technique |
|---|---|
| `examples/screens/absolute.json` | X/Y, min/max, individual border/outline/shadow, Bar, Line |
| `examples/screens/flex.json` | Column/Row, grow, percentages, nested containers |
| `examples/screens/grid.json` | px/content/FR, spans, and stretch |
| `examples/screens/nested.json` | Repeatable cards inside nested containers |
| `examples/screens/shared.json` | Shared named style, Button, CHECKED/PRESSED, part/state |
| `examples/screens/widgets.json` | Slider/Arc/Textarea/Dropdown/Switch/Image: typed parameters |
| `examples/screens/component.json` | 240×120 component for independent `mount` across two owners |

In the "Screens" editor, select an example in the MVP list and click "＋ MVP". That creates a new document while keeping existing ones. The shared bar above the preview has "Apply to MCU", "Auto-apply", and "Validate". In the simulator, CBOR compilation is checked; LVGL does not execute there. Applying to a real device becomes available once the screen ABI matches. Screen auto-apply is initially off; when enabled, it waits for an ACK and then sends the latest accumulated state. The ACK returns the result, error node/opcode, bounds, and frame number after rendering.

Transport is placed on `/screen-ws`. Incoming data enters a bounded queue rather than calling LVGL from the network callback. The old `/ws` for styles is kept; successful style application returns the style demo screen. A physical board running older firmware does not become compatible just by updating the website.

In single-component mode, `/component-ws` uses the same screen codec and shared bounded queue. `component_preview.cpp` validates the description shape, creates an instance via `ScreenRuntime.mount()`, and rebinds `StyleRuntime` to the `sample` node. Named styles, `copy`/`merge`, and their slots are preserved. On failure, the previous object and its attachment are kept. `StyleRuntime.set_target()` supports temporary detachment and a weak handle to a deletable object. The `INFO` capability `component_preview` lets the new website detect support for the "Kind" switch.

## Reproducing Checks

```powershell
node tools/screen_contract.mjs
node tools/screen_examples.mjs
npm test
& tools/test_native.ps1
npm run build
node tools/pack_assets.mjs
& tools/build_s3.ps1
```

Standalone conversion: `node tools/encode_screen.mjs examples/screens/grid.json local/grid.cbor`. The example generator also writes CBOR and corrupted fixtures to the gitignored `local/screen-fixtures`.

The native test checks real LVGL layout, widget properties, selected styles, freeing the input buffer, multiple owners, nested reentrant invocation, repeated replacements, and teardown. Browser testing confirms the editor/compilation/CSS approximation; it does not replace LVGL execution or LCD observation.

## Host Viewport

Since 2026-10-30, `ScreenRuntime` and `ProjectService` accept a trailing optional `ScreenViewport` argument. `Declared` (default) preserves the check requiring display and description dimensions to match during standalone loading. `Display` lets a description open at the current display size, giving the root the actual LVGL area. Nested pages continue to use the existing `fill`/`declared`.

When the LVGL display changes size, its root screens follow the new resolution; authored Grid/Flex, percentage sizes, and FR are recalculated by LVGL itself. Reloading CBOR or recreating bindings is not needed for this. Pixel coordinates remain authored pixel coordinates. Mode selection belongs to the host, is not a new project field, and does not change the wire ABI. For the new C++ arguments, the library must be rebuilt. See [decision](adr/ADR_20261030_core_display-viewport.md) and [Windows acceptance report](reviews/REVIEW_20261030-2_examples_windows-resize.md).
