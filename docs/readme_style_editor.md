# Visual Style Editor

[Русский](readme_style_editor.ru.md)
The primary workflow uses fields and toggles. Writing JSON by hand is not required. The same editor is available on the dev server `http://127.0.0.1:5298/` and embedded in the S3 firmware. The physical device address is stored in the local project catalog and local verification materials.

## Layout and Preview

The redundant top spacing/quick-settings schematic has been removed. Properties are edited in dense nested blocks: geometry, appearance, graphics and text, effects, layout. On the right is a CSS preview of a single component; a splitter lets you resize its area. Device tasks appear on the right only in `INFO`. For the screen tree, a separate "Screens" mode has been added; see the [JSON and MCU runtime description](readme_screen_model.md).

The preview has a configurable pixel resolution, automatic or manual zoom, and a grid. It is a browser approximation, not LVGL execution or an LCD capture. The new editor sources are available on the dev server; their presence there does not mean the current physical board has already been updated.

Testbed fonts: `default`, `montserrat_20`, and `montserrat_28`. Selecting one does not upload a new font to the MCU: it picks an already registered resource.

Densities set the font size of the editor fields and labels: Nano — `12 px` (preserved), Compact — `13 px`, Normal — `14 px`. Field height is `16` / `23` / `25 px` respectively. In Nano, the gap between fields and rows is `0 px`; in Compact and Normal, it is `2 px`. Row height equals field height plus gap; in Nano that is `16 px`. Dimensions and fonts of the virtual LVGL screen itself do not change with UI density.

The preview toolbar uses icon buttons: send — apply document, lightning — auto-apply, checklist — validate CBOR. Actions have tooltips and accessible names. The validation result stays on the same line; the full text is available in a tooltip. Zoom, grid, component kind, and text are also marked with icons, while the corresponding fields keep accessible labels.

## All Properties

129 LVGL 9.6 properties are organized into 19 groups. There is name/type search, a group filter, and a "Set only" mode. Depending on the C type, the editor uses:

- an integer input with type bounds;
- a color picker and HEX field;
- a boolean toggle;
- a dropdown of allowed enum values;
- independent bitmask checkboxes;
- a selector of registered fonts;
- a resource name field with suggestions of available resources of the matching type.

An empty field means no own value is set; `0` remains explicitly set. Clearing deletes the own property, after which the value can come from `copy`/`merge` or LVGL rules. Numbers must not be mistaken for reading all effective properties back from the MCU.

The clear cross sits inside on the left and does not participate in layout flow. In Nano, numeric inputs keep a width of `60 px`; in Compact and Normal, `64` and `68 px`. HEX fields add `15 px` for the button; dropdowns reserve left padding permanently, and the button appears on hover. Text and element geometry do not shift when the clear cross appears.

Composite methods are available in advanced settings. For editing, they expand into individual properties. For example, changing `pad_left` after `pad_all=18` preserves the remaining three paddings at `18`. Overlapping instructions are never sent simultaneously.

All 128 shared methods are covered: direct editors for 129 properties plus composite shorthands. A resource parameter does not become a loaded image/gradient/animation merely because its field exists: the application must register the corresponding resource. In this demo only three fonts are registered; generic resource fields do not replace an uploader or binary resource editor.

## Applying and Feedback

"Apply to MCU" sends the generated binary CBOR over WS. "Auto-apply" sends the first change immediately; while waiting for an ACK, the latest variant is kept for the next send. JSON, HEX, and CBOR→JSON are located in advanced details for diagnostics.

The board address, current style document, and auto-apply choice are persisted in browser `localStorage`. On page load, the connection is established automatically. When WS drops, the editor retries with a `1…10 s` backoff; a stalled connection attempt times out after `5 s`. When auto-apply is enabled, the current style is sent upon reconnect. Edits made while awaiting a reply are coalesced: the latest variant is sent next. `INFO` is polled every `5 s`; a changed `boot_id` or decreased `uptime` indicates a board reboot. HTTP and WS have separate status indicators.

In the demo, the IP is shown as a separate label at the top-right of the LCD, above the experimental object. The address updates once per second from the network interface state; when disconnected, `IP: offline` is displayed.

Scopes are global and screen. `copy`, ordered `merge`, and own fields keep the full-replacement semantics from the [protocol](readme_style_protocol.md). The "Attach to screen" checkbox corresponds to `attach`; unchecking it does not detach an already attached entry with the same name.

After a successful synchronous render, the "Read back from MCU" block shows actual X/Y, W/H, border, colors, and frame counter. The detailed reply also includes control RGB565 pixels of the background and top border from the last submitted display framebuffer. That is readback, separate from the request echo. Optical visibility of the panel is confirmed by observing the physical LCD itself.

The shell stays fixed while working panes scroll independently; the task table is shown only in `INFO`. Opacity units are `0…255`; other numeric fields preserve LVGL API units rather than CSS syntax.

## Tooltips

In the appearance menu (next to themes and density), the "Show tooltips" toggle enables or disables popup tooltips across the entire editor. The choice is saved in browser settings and takes effect immediately, including closing an already open tooltip. Appear delay on hover and keyboard focus is `600 ms` (previously `250 ms` on hover). `Escape` closes the tooltip.

Property filters have a stable layout: on a narrow pane, search and group occupy the first row while "Set only" takes the second; on a wide pane, they sit on one row. Space for the vertical scrollbar is reserved so toggling the filter does not shift controls. Coordinates, dimensions, border, and frame number read from the MCU are shown in a shared table; colors appear in separate aligned rows. Missing values are marked `—`, while zeros are preserved.

The appearance menu closes automatically `1.5 seconds` after the pointer leaves it. Moving the pointer back into the menu cancels the timer. Keyboard focus inside the menu keeps it open; `Escape` closes it and returns focus to the appearance button. Auto-close does not steal focus from another element on the page.
