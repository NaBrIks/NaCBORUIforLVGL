# Generating LVGL UI via JSON

[Русский](readme_assistant_authoring.ru.md)
The model writes layout and styles in the `NaCBORUIforLVGL` JSON language. It is a declarative
notation for LVGL object creation, method calls, and nesting. Visual design
is determined by the author's request; Grid/Flex have priority without forbidding other approaches.
[LVGL documentation](https://docs.lvgl.io/) explains the library itself; our JSON format
is explained by the documents below.

## System Prompt and Two References

- [Main system prompt](../packages/authoring-prompts/assistant-system-prompt.md) (Russian original: [assistant-system-prompt.ru.md](../packages/authoring-prompts/assistant-system-prompt.ru.md)):
  mapping LVGL concepts to JSON, data/events, project workflow;
  complete 2×2 Grid example with two buttons, a checkbox, and value input.
- [Layout reference](../packages/authoring-prompts/assistant-layout-reference.md) (Russian original: [assistant-layout-reference.ru.md](../packages/authoring-prompts/assistant-layout-reference.ru.md)): all
  built-in types and supported methods, exact JSON forms, parameters,
  enumerations, parts/states/flags, bindings/events, and nested pages.
- [Styles reference](../packages/authoring-prompts/assistant-styles-reference.md) (Russian original: [assistant-styles-reference.ru.md](../packages/authoring-prompts/assistant-styles-reference.ru.md)): all
  active appearance methods and enumerations, local/named styles,
  stacking multiple styles, and selectors.

The Russian `*.ru.md` files are the owner's editable originals. The English translations
sit alongside them under the same names without `.ru`, and those English files are passed to the model.
`Designer.Core` embeds the three English files into the application build and passes
them to SPLA as system instructions. After modifying the files, the application must
be rebuilt. `packages/authoring-prompts/guide.mjs` reads the same bundle for documentation
checks. Designer's external MCP serves the full bundle via
`get_authoring_instructions`, while `get_ui_reference` retrieves an individual
section. After editing a Russian original, update the English file. The JSON example also resides in
[agent-grid-controls.json](../examples/screens/agent-grid-controls.json).

The references are maintained JSON documentation, not a dump of the internal contract.
`tools/assistant_reference.mjs` now only checks method/enumeration completeness
and example validity in both language versions. It does not rewrite files or
erase manual explanations. `contract`/`contract:check` use this check.
The version and actual byte size of the delivered text are visible in the log. The instruction
contains no CBOR, ABI, or numeric converter command codes.

## Target Catalog

Actual components, resources, sources, and actions are published by the application via
its existing API. Authored JSON is validated by the common codecs. The catalog must not
be invented from a tutorial example; `writable`, events, and execution are validated by the registry.

By default, Designer works with the device's HTTP/CBOR API directly.
On Windows, [the player's built-in MCP and Designer's external MCP](readme_mcp.md)
are separately available.

## Verifying the Result

Authored JSON is compiled by the common codecs and sent to `ProjectService` via the
existing API. Saving and showing are separate; the revision of the saved and shown
project is checked separately. Browser `NativeViewer` receives a real LVGL frame
directly via `NaWServer`. In direct API mode, the
`get_display_frame` tool captures the completed preview frame from Designer. The Windows
player's built-in MCP independently returns a PNG of the actual LVGL frame.

The model, history, reasoning, and tool loop are executed by SPLA inside `Designer.Core`.
For external compatible endpoints, Designer uses SPLA's HTTP MCP client.
References and experiment logs stay in ignored `local/`.

[MCP Status](readme_mcp.md) · [LVGL Frame](readme_display_feedback.md) ·
[Designer](https://github.com/NaBrIks/NaCBORUIDesigner).
