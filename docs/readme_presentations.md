# Shared formats and conditional presentation

[Русский](readme_presentations.ru.md)

DataRegistry owns typed raw values. Project/screen `formats` own presentation;
node `presentations` choose a format and supply arguments. The same format can
serve labels, text areas and native methods accepting text. Non-text methods use
ordinary presentation expressions, including comparisons and `select`. Color
belongs to shared styles selected through the existing common `state` method.
Application alarms may be separate data sources shared with web/headless clients.

```json
{
  "formats": {
    "pressure": {
      "parts": [{"arg": 0, "kind": "number", "scale": 0.00001, "decimals": 2}, " bar"],
      "unknown": "--"
    }
  }
}
```

A node uses `{"method":"text","value":[{"source":"pressure_pa"}],"format":"project:pressure"}`
in its `presentations` array. `screen:pressure` explicitly selects a screen
format. References never depend on shadowing. Multiple numbered arguments can
appear repeatedly in one format; text parts are literals. `kind:"text"` accepts
scalar values. Integer and floating data both work with `kind:"number"`; their
physical scale is explicit, never inferred from the C++ type.

Numeric order: multiply by `scale` (default 1), add `offset` (0), optionally round
to `step`, optionally `clamp:[min,max]`, print `decimals` (0..6; omitted means
15 significant digits), optionally `trim` trailing decimal zeros. Step rounding
is half away from zero. There is no formula parser. A missing argument source
selects the format's `unknown` text (default `--`); a wrong type, nonfinite result
or overflow returns an error and retains the last successfully applied value.

`format` also accepts a `select` expression whose leaves are literal qualified
format references. This switches the complete conversion and text definition.
All branches are validated at load; only the chosen branch executes. Boolean
`and`/`or`, comparisons against another source and existing arithmetic use the
same operators as legacy bindings. A condition can set another component's
`state` or `value` without formatting text.

The PC codec compiles expressions to numbered CBOR commands. Format definitions
are bounded CBOR byte strings, shared once per project or page instance. The
runtime reads their cursors directly, evaluates into temporary values and calls
the existing `execute_bound_method` component dispatcher. It does not build a
second persistent expression tree or retain transformed measurements.
Wire assignments are in [presentation-api-v1.json](../contracts/presentation-api-v1.json).
A live device must advertise `presentation.version:1`; old devices fail authoring
validation rather than silently accepting the feature.

Limits: 32 formats per scope, 32 parts per format, 8 arguments, 16 KiB total
format programs per scope, 4 KiB rendered text, 128 legacy+presentation rules per
screen. The existing 8 KiB project manifest and 32 KiB screen packet limits also
apply. Format programs are checked for structure, depth, arity, indices and UTF-8;
registry replacement is transactional. Errors use existing binding diagnostics.

One subscription still belongs to each page. Each rule stores its dependencies
and last source revision. Notifications scan this small list; unrelated rules
skip evaluation, and unchanged results skip setters. Tracking is at source
level, not individual object fields. Hidden pages refresh when activated.
`ScreenRuntime::request_update()` and `ProjectService::request_update()` schedule
reevaluation of active pages through `DataRegistry::flush()` without rebuilding.
No format-change observers exist. Editing a saved project uses the existing
`ProjectService::refresh()` rebuild path.

`LVGL_CBOR_NUMBER_FORMAT=snprintf|to_chars|streams` selects the existing backend
at CMake configuration time in ESP-IDF and Windows Player; default is `snprintf`.
No `{fmt}` dependency is added. Windows tests do not establish MCU Flash/RAM cost.

The existing Windows demo's **Форматы** tab contains 10 components, 3 arguments
each and 20 rules; buttons select units, integer/floating samples, alarms and
unknown data. **Обновить** invokes the explicit refresh action. Run
`node examples/windows_player/test-presentations.mjs` after building the player.
The native `nacborui_presentation_tests` also verifies malformed programs, lazy
conditions, transactional format replacement and selective updates of both old
bindings and new presentations. `nacborui_binding_tests` runs existing lifetime
and retained-argument regressions. The browser preview uses the same JS evaluator;
author shared formats/presentations through project JSON (no new form editor).

Decision: [ADR](adr/ADR_20261115_data_cbor-presentation-formats.md).
