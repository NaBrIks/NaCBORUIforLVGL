# User Schemes and Style Stack

[Русский](readme_appearance.ru.md)
A scheme can change colors, radii, borders, lines, spacing/padding, and states. It is not
limited to a palette. Flex/Grid and page structure remain an ordinary screen
description, which is also editable via MCP. Style execution uses the
existing `StyleService`/`StyleRuntime` and LVGL; there is no separate theme engine.

Selecting semantic colors, compact status cues, and checking on the target display are described in the [color and contrast guide](readme_color_contrast.md).

## Windows Demo

```powershell
npm run player -- examples/windows_player/registry-demo.json `
  --schemes examples/windows_player/registry-schemes.json --no-settings
```

Buttons on a single page:

| Variant | Appearance |
| --- | --- |
| Strict Classic | Light background, blue accents, square corners |
| Space Future | Dark background, cyan lines, angular elements |
| Pink Pony | Light pink background, pink accents, rounded elements |

Pressing invokes the ordinary action `ui.select_scheme`; the `ui.scheme` source
confirms the selection, and bindings update the label and the buttons' checked state.
Objects and subscriptions are not recreated when switching this application scheme.
The old catalog with four schemes remains standard for the main demo.

`--schemes` accepts a custom `nacborui-windows-schemes-1` file. It holds from 1
to 8 variants with arbitrary IDs matching `[a-z][a-z0-9_]{0,11}`. The specified `default` must
exist. Each variant has `name` and ten required colors:
`canvas`, `surface`, `surfaceAlt`, `border`, `text`, `muted`, `bar`, `barText`, `primary`, `hover`.
Optional `roleOverrides` specifies ordinary props for an existing style role:

```json
{
  "button": {"radius": 14, "border_width": 1, "border_color": "#943d68"},
  "panel": {"radius": 18, "border_width": 1},
  "button_focus": {"outline_width": 2, "outline_pad": 2}
}
```

This is the `roleOverrides` content inside a variant, not an entire file. Full example:
[registry-schemes.json](../examples/windows_player/registry-schemes.json).
An unknown role is rejected; properties, types, and available resources are checked
by the common style codec. Its restrictions are not bypassed by this format.

Role palette/geometry changes by replacing the contents of its stable style and calling
`lv_obj_report_style_change`. A color or radius set locally on a component
can override the scheme — leave such an override only intentionally.
The number of roles and `Appearance` actions belong to the example, not to the public UI core.

## Multiple Styles on One Component

A node in a project can look like this (fragment):

```json
{
  "id": "apply", "type": "button", "props": {"text": "Apply"},
  "styles": [
    {"ref": "global-dynamic:design.button"},
    {"ref": "screen:button_size"},
    {"ref": "global-dynamic:design.focus", "state": ["FOCUSED"]},
    {"ref": "screen:focus_override", "state": ["FOCUSED"]}
  ]
}
```

In the Windows example, selector buttons combine a global Appearance role, screen
geometry, and multiple states. The screen `focus_override`, attached later
with the same selector, overrides `outline_width`, while the outline color remains with the shared
role. Switch and slider `INDICATOR`/`KNOB` parts have their own style references.

Account for actual LVGL part/state specificity. You cannot reduce every property
conflict to "last one always wins": the selector, local style, and
inheritance of supported properties all matter. A nested page has its own screen
scope and can reuse shared global project styles.

`copy`/`merge` when building a named style produce a snapshot of properties. Attaching
multiple standalone styles produces a stack. Changing the original `copy`/`merge` source by itself
does not rebuild a derived style; mutating attached styles updates objects.

## New Styling via Project Documents

Named styles live in `project.styles`. New names do not require a new
C++ ID or a separate theme registry. Read `capabilities` and the current project,
preserve needed bindings/events/pages, create styles and ordered `styles[]`
references, then validate the document with the common codecs.

Previewing a draft and persistent saving remain separate operations of the existing
`ProjectService`/HTTP API. Preview does not write storage; save checks revision and does not
switch the display. On conflict, re-read the project first. A compilation error
does not replace the working UI.

Author styling is project content, whereas an application Appearance catalog
is registered separately by the application. For selectable variants of a portable UI,
use ordinary pages/references and events or the existing scheme catalog.

[Windows API](readme_windows_api.md) · [MCP Modes](readme_mcp.md).
