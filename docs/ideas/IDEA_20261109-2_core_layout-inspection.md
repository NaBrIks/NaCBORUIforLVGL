# Proposal: Actual Grid/Flex Diagnostics

[Русский](IDEA_20261109-2_core_layout-inspection.ru.md)
Status: analysis. Per subsequent owner instruction, only one option was implemented:
a single shared "Type instead of number" checkbox: large individual digits or G/F; see readme_layout_debug.md.
The Grid lines overlay and a separate read-only inspector remain a proposal.

## Observed Example

Saved `canvas/controls` is an ordinary `obj` with `LV_LAYOUT_GRID`: two `1fr/1fr` columns,
three `110 px` rows, `pad_column=70`, `pad_row=46`, top/bottom=4. Six ordinary `110×110`
buttons are centered in cells. Shared style `tile` sets `radius=20`, `border=1`,
`shadow_spread=3`, and `shadow_opa=185`; individual buttons have per-button colors and `shadow_width=20`.
Verified via MCP: inside `controls` there are 6 `button`, 9 `obj`, 19 `line`, 1 `label`, and 6
`ui:polygon_button`. The latter are leaf/home/bell/thermostat tab and two
curtain halves. This is a general native component for an arbitrary shape, not screen-specific
code. The outer six tiles are standard LVGL `button`s. Diagnostic
outlines and digit masks are added independently of the original styling.

## Styles Only

The type can be read from `lv_obj_get_style_layout(obj, LV_PART_MAIN)` to choose a
`G`/`F` mask background. This option changes only appearance, not geometry. A repeating tile can contain
a letter; LVGL has no separate style-based corner pseudo-label. Exact corner placement
cannot be promised without separate drawing/object creation or generating an image sized to the container.
A single `bg_image_src` does not stack two images, so `G/F` and a digit must be combined
in one pattern or selected by mode. Per a later decision, two separate `G`/`F` masks (64 bytes) were added,
without combining the letter with a digit.

There is no style property to show computed grid lines. A regular bitmap grid is
decorative and does not match arbitrary `FR`/`CONTENT`, `span`, and empty cells.

## Read-Only Code When Debug Is Enabled

Capture an immutable snapshot on request in the serialized UI context after
normal layout: layout, parent/child, coords/content coords, padding/border,
scroll, flags/state, flex flow/alignment/grow, grid descriptors/cell position/span.
Use public getters/has/read APIs; do not mutate properties of the inspected UI,
do not start a separate timer, and do not build a custom layout engine. The snapshot can be
shown in an inspector alongside the frame. Displaying the overlay labels themselves requires
render/DOM, while the inspected LVGL tree remains untouched along that path.

In current LVGL 9.6, `grid_update` computes track `x/y/w/h` locally and frees them
via `calc_free`. Public getters provide track descriptors and actual child
rectangles, not a ready table of final tracks. Child boxes do not equal cells (in the example,
buttons are centered). For all `FR`/`CONTENT`/sub-grid/span cases, the exact grid cannot be
reconstructed from those getters alone without duplicating LVGL logic. Do not rely on
private fields/temporary buffers and do not duplicate the grid calculator. If an exact grid
is needed, discuss exporting already computed tracks from LVGL separately; do not do it now.
