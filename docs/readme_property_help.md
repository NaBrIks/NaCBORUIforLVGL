# Editor property help notes

[Русский](readme_property_help.ru.md)

The concise Russian descriptions in `frontend/src/style-help.js` were compiled from documentation in the local LVGL 9.6.0 source tree:

- `docs/src/common-widget-features/styles/style-properties.mdx` — property semantics, units, and defaults;
- `docs/src/main-modules/draw/draw_descriptors.mdx` — box shadow and drop shadow;
- `src/core/lv_obj_draw.c` — applying drop shadow to draw descriptors.

Official online sources: [style properties](https://lvgl.io/docs/open/master/common-widget-features/styles/style-properties), [draw descriptors](https://lvgl.io/docs/open/master/main-modules/draw/draw_descriptors). Online `master` may diverge from the pinned version; local 9.6.0 sources were checked for implementation.

`shadow` is the object rectangle's shadow; `drop_shadow` is the rendered shape's shadow. `drop_shadow_opa` defaults to 0: opacity must be set to make it visible, not just radius. Drop shadow allocates a temporary buffer.

The current test bench applies the style to a `Label` (`examples/s3_style_lab/main/main.cpp`, selector 0 in `src/style_runtime.cpp`). Line/Arc/Image properties apply to their respective draw elements and do not create new widgets. A successful CBOR response does not guarantee a visible effect for an arbitrary property on a Label. Simulator mode does not execute LVGL.

Clearing a field removes the explicit value: the base style, theme, or LVGL default takes over. That does not always mean zero or disabling the effect.
