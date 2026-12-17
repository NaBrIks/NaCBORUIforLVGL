# Tree diagnostics with standard LVGL styles

[Русский](readme_layout_debug.ru.md)

Under the preview header, a **table** is permanently visible. Depth numbers appear once in the header row. Four rows below them appear in exact order:

1. Border — outline checkboxes.
2. Border RGB — individual outline colors.
3. Background RGB — individual mask colors.
4. Background — mask checkboxes.

No separate repeated depth numbers appear next to checkboxes. For a typical number of levels the table is compact; large sets scroll within their own area. Default colors follow the rainbow palette (ROYGBIV), repeating after violet.

Next to global settings is one **G/F** checkbox. Unchecked shows a large depth digit; checked shows a large G (Grid) or F (Flex). Without Grid/Flex, no letter appears. `α` controls diagnostic background opacity, and `px` controls border thickness. Explanations and accessible names are localized; long descriptions live in tooltips only.

Below that are stroke thickness (**3 px default**, 1–16 px allowed) and digit opacity (0–255, shown as percentage). Changes are sent on commit/release rather than on every pointer move. Zero opacity removes the digit style.

Depth 0 is the root LVGL object. Real parents are counted, including roots of nested pages and internal child objects of widgets. Hidden cached objects are loaded as well. The list updates when a fresh frame arrives via the refresh button; newly discovered levels start unchecked when an explicit set is active. The public settings array limit is 256 levels, matching `DataRegistry`.

Settings are transient, excluded from project JSON/CBOR, preserved across load/preview/refresh, and not persisted across process restarts. After a confirmed MCP action, a new frame arrives automatically. When disconnected/unsupported or while a model response/parameter change is in flight, controls are disabled.

## Masks and memory

Each tile is a standard LVGL **A1** image — a 1-bit mask itself: 0 is transparent, 1 is visible. Color comes from `bg_image_recolor`, overall opacity from `bg_image_opa`. Gaps remain completely transparent. No opaque backing is added.

**16×16 / 8 = 32 bytes per tile, ten digit tiles = 320 bytes of mask data; G and F add 64 bytes, totaling 384 bytes.**
This size is enforced by a compile-time `static_assert`. It is not the size of the entire feature or total RAM consumption: descriptors, shared `lv_style_t` instances, object references, and the small selected-depths list exist separately. LVGL's internal decode/cache buffers remain LVGL's responsibility and are excluded from this figure; they were not rewritten or separately measured by owner decision.

All twelve masks and descriptors are static and shared; no separate image is created per component. For each active level, shared styles are lazily created for the actually encountered layout variants: no layout, Grid, or Flex, owned by the composition. No style is created for disabled levels. Standard LVGL performs the drawing: there is no overlay, draw callback, or timer.

## Runtime, API, and MCP

`ScreenRuntime` / `ProjectService` provide the global toggle `set_layout_debug(bool)` and `set_layout_debug_options(LayoutDebugOptions)`. Options include global `layout_type`, `opacity`, `outline_width`, and a depth-indexed `levels` array. Each entry holds `outline`/`digit` flags and two RGB colors as `uint32_t`. Colors occupy **8 bytes per level**; flags, alignment, container, `lv_style_t`, and style properties are accounted separately. Masks are never copied.

The shared style for an active level/layout variant contains only enabled properties. When options change, old styles are detached from live objects first, then freed; new ones are attached through the same standard mechanism. There are no draw callbacks or overlays. `outline_pad=-outline_width` draws a normal outline inward without altering geometry. Custom components may interpret outline differently.

In the existing Windows `DataRegistry`:

- source `ui.layout_debug`: `opacity`, `outlineWidth`, `layoutType`, `levels`, and `maxDepth`;
- action `ui.layout_debug_options`: the same settings without `maxDepth`;
- action `ui.layout_debug(bool)`: global toggle for the native menu; turning on an all-off set enables outlines for existing levels.

Each `levels` item (index = depth):

```json
{"outline":true,"digit":false,"outlineColor":16724016,"digitColor":16724016}
```

Combined action argument:

```json
{"opacity":192,"outlineWidth":3,"layoutType":false,"levels":[{"outline":true,"digit":false,"outlineColor":16724016,"digitColor":16724016}]}
```

Colors are passed as numeric RGB `0–0xFFFFFF`. Designer invokes the action through the shared catalog and existing API. In MCP mode, SPLA invokes the available tool of the selected endpoint. Depth metadata refreshes upon frame capture.

## Limits

Transparent parents show through: enabling many depths at once can still create visual overlap. Phase shifts of the pattern across depths are not guaranteed: LVGL anchors tile origin per object rather than in a global coordinate space. Selecting one or a few depths of interest is recommended. Outlines can be used without digits.

The diagnostic pattern temporarily replaces any regular background image. Local properties, state-specific styles, and custom native drawing can override it. A single color does not guarantee contrast over every background; frame downscaling affects readability. Objects created or reparented later by application code outside page loading are not observed via special callbacks: change settings again to reapply.

## Checks

Native composition/screen/project tests passed: invariance of coordinates, content dimensions, and scroll state, mode independence, opacity, depth selection, new and cached pages, and flag/options persistence across refresh.

```powershell
node examples/windows_player/test-layout-debug.mjs path/to/nacborui_player.exe
```

Real Windows target over NaWServer and real MCP: A1 renders, separate modes, selected depth, zero opacity, and empty depth set all work. After disabling, the BMP matches the original byte-for-byte; the project and its revision are unchanged. On Windows UI and Android emulator, only depth 2 with opacity 128 was selected; MCP confirmed the exact same state and identical preview-stage geometry before/after. Settings/PNGs/measurements reside in ignored `local/`. Physical phone, MCU, and monochrome displays are not claimed by this check.

## Shaped buttons and tile bleed past the frame

The remote's shaped buttons use the shared native component `examples/common/polygon_button`, not standard `lv_button`. Shape/nesting/parameters/events are authored in JSON through shared codecs and MCP. Its C++ `DRAW_MAIN` handler draws a custom vector path and uses `outline_color`/`outline_width`, not `bg_image_src`. Therefore the outline is visible while no digit background tile appears on the shape itself. That does not indicate a different depth level. The outline of such a shape follows the path; `outline_pad` is not a polygon offset.

A separate isolated test confirmed a clipping defect in LVGL 9.6's software renderer: on a 37×29 label with a 16×16 A1 tile, 76 digit pixels appeared outside its bounds. The tiled helper computes `clipped_img_area`, yet the fast A8 path in `img_draw_core` uses full `img_coords` rather than the passed `clipped_img_area`. A1 decodes to A8 and thus hits this branch. The border stays on the true bounds while the edge tile bleeds beyond them. This is not a change in widget width/height or padding.

At the owner's request, the explanation is recorded here; LVGL sources and `polygon_button` were not patched. The repro and raw captures reside only in ignored `local/layout-tile-repro`.

The future G/F indicator and read-only inspection are discussed in the [proposal](ideas/IDEA_20261109-2_core_layout-inspection.md); that is not a currently implemented feature.

## Depth number or actual layout type

The global `layoutType` switch toggles content across all enabled labels: `false` shows depth digit modulo 10, `true` shows G/F. When applying diagnostics, the runtime reads `lv_obj_get_style_layout(object, LV_PART_MAIN)` without guessing from JSON or names. There are no extra objects, overlays, callbacks, or forced layout passes. Diagnostic styles do not set layout. Layout changes made by application code after applying are not tracked by a separate observer: reapply settings. Actual Grid cell lines are not drawn by this mode.

The MAUI Designer (previously located in `tools/designer`) has been extracted to a separate repository, [`NaCBORUIDesigner`](https://github.com/NaBrIks/NaCBORUIDesigner): it is the project's standalone configuration app, not part of the Windows demo. Shared SPLA Core and the platform App live there.
