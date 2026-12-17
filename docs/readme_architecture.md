# Stage One Architectural Direction

[Русский](readme_architecture.ru.md)
Design decisions and sketches from October 2026 are preserved here. Current behavior
is described in the guides on [projects and API](readme_projects.md),
[bindings](readme_bindings.md), [nested pages](readme_page_composition.md),
and the [fast executor](readme_fast_executor.md).

Owner clarification 2026-10-21: for named styles, adopt a minimal split between global styles and screen-specific styles. Their storage and replacement are defined by our project, not dictated by LVGL. Do not unnecessarily introduce an unused-style garbage collector, extra ownership classes, or arbitrary dependency chains. The first implementation establishes full replacement of an entry at a stable address; freeing scopes on screen switches remains to be implemented. Screen styles in this sense are not identical to local properties of a single object (`lv_obj_set_style_*`) in the LVGL API.

Table numbering clarification 2026-10-21: each API family is handled separately and has its own signature numbering starting from zero. After comparing options in the first experiment, **one shared table** was chosen: the low byte is the sequential method index in that family, and the high byte is the checked signature. The numbering is pinned in [JSON contract v1](../contracts/style-api-v1.json) separately from HTML sorting. The option of separate tables per signature is preserved for comparison in the report.

The [initial variant](ideas/IDEA_20261020_data_event-message-bindings.md) was refined by the [adopted data/events ADR](adr/ADR_20261022_data_bindings-and-events.md): the tree loader is independent of message adapters, and the application registers typed symbolic sources and actions. The registry accepts values it owns or boundedly decoded CBOR. BLE/TPMS/GPS adapters live outside the core. A separate Subject per field is not needed.

[Model evolution](readme_bindings.md): the event handler extracts demanded values into a named registry, while bindings define dependencies and property updates. Demand is composed of persistent subscriptions and screen subscriptions; a single value can serve multiple elements. Persistent subscriptions keep running during screen switches. At power-on, an unknown value is displayed as `--`; on return, the last known value is used if it continued updating or is available from the application. Hiding and destroying a screen are distinct.

```text
JSON (editable source)
  -> conversion on PC
CBOR (symbolic names, typed values)
  -> decoder on device
Description executor
  -> LVGL objects, styles, and bindings
```

Document delivery and resource loading must have explicit boundaries with the executor. For the first styles experiment, binary CBOR over WS was chosen; file loading and full-screen delivery are not yet implemented. New screen composition uses widgets, data sources, and actions already available in firmware.

The lifecycle of the input buffer, strings, templates, LVGL objects, and subscriptions must be specified. Being able to free the input CBOR after creating a screen is a design subject, not a ready guarantee.

Comparison with XML must separate the parser, executor, stored descriptions, and LVGL's own memory. Accurate numbers will require the same screen, same capability set, fixed versions and build flags, map-file comparison, and peak heap comparison.

## Composing Named Styles: copy and merge

Owner instruction 2026-10-21: organically incorporate `lv_style_copy` and `lv_style_merge` into the minimal model of global and screen styles. These are operations for composing a standalone style; they introduce no additional ownership scopes.

The early composition sketch below is not exact v1 JSON. The implemented document contains fields `scope`, `name`, `copy`, `merge`, `attach`, `props`; enumerations accept LVGL names such as `LV_TEXT_ALIGN_RIGHT`.

```json
{
  "pressure_warning": {
    "copy": "global:base_text",
    "merge": ["global:large_text", "global:warning_colors"],
    "props": {
      "text_align": "right"
    }
  }
}
```

Proposed fixed order: initial `copy`, then `merge` items in array order, then own `props`. Key order in a JSON/CBOR map does not govern execution. `copy` replaces the target's property set; `merge` adds properties and overrides matching ones; own properties have the final priority. All three fields are optional.

Copying does not create a persistent link to the source style. Subsequent changes to the source do not by themselves change a previously composed style. Re-obtaining the result requires explicitly re-executing its description; automatic propagation along copy chains is not intended. References to external resources inside copied values require respecting the lifetimes of those resources themselves.

On an empty style, copying one source and merging one source yield the same property set; the difference between operations matters for an already populated target. In implemented v1, the command completely replaces the result, so properties removed from the description are not retained. The slot holds a stable `lv_style_t` address.

Attaching multiple styles to an object simultaneously is a separate LVGL mechanism, not the `merge` operation. In the first demo, one named style is attached to MAIN/DEFAULT; scopes and reference limits are described in the report. Semantics are verified against [LVGL 9.6 sources](https://github.com/lvgl/lvgl/blob/v9.6.0/src/misc/lv_style.c) and a native integration test.
