# SeMaps: Project Architecture

[Русский](readme_semaps.ru.md)
`nacboruiforlvgl.semaps` opens the `docs/diagrams` workspace relative to the checkout root. The `nacborui` model contains four authored views:

| View | Purpose |
|---|---|
| `v_architecture` | Editor, codecs, native APIs/services, storage, and LVGL |
| `v_live_data` | Autonomous generator → CBOR event queue → DataRegistry → bindings/LVGL and WS |
| `v_readme_overview` | Overview for README. Editors, shared format, LVGL runtime, and platforms |
| `v_readme_live_flow` | Diagram for README. Flow of values into LVGL and return path of actions |

This is an authored logical model, not an automatically extracted C++ symbol graph. Contracts are described in [projects](readme_projects.md), [bindings](readme_bindings.md), [composition](readme_page_composition.md), and [demo events](readme_demo_events.md).

## Running SeMaps

```powershell
semaps nacboruiforlvgl.semaps
semaps check nacboruiforlvgl.semaps
```

The project file specifies a dedicated port `42761`. The actual URL and reachability must be verified after launch. Do not occupy local port `443` and do not stop third-party services for the map port.

## Modifying the Model

The model should be edited through SeMaps's own MCP. Before writing, check that `list_projects` points to `nacborui`, read the relevant views, and compare descriptions with the sources. After making changes, save the model, check for unsaved changes, render the modified view, and run `semaps check`. Registry/view JSON files are not edited manually. SeMaps MCP manages architecture, not the UI target.

## Export and Currency

The README views are saved in the model and exported via `render_view` to [overview](images/readme-overview.png) and [data flow](images/readme-live-flow.png). Short English labels suit both versions of the README. In the flow diagram, solid arrows show values and dashed arrows show events.

The model covers Direct API, the optional built-in Windows MCP, and the loopback Designer MCP with completed preview frames. Details are in the [MCP guide](readme_mcp.md) and the [display frame transfer description](readme_display_feedback.md).
