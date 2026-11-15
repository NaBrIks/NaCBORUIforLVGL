# Designer drag and selection contract

[Русский](README.ru.md)

`DesignerDragRegistry` is the shared C# registry for pointer drag and touch/keyboard
select-then-apply. All supported source/target pairs live in its `Rules` table.
There is no component-local compatibility switch and no dynamically loaded plugin.

`wwwroot/js/designer-drag.js` uses delegated Pointer Events inside WebView.
`data-designer-drag` marks a source containing a `data-designer-drag-select`
button. `data-designer-drop` marks a destination containing a
`data-designer-drop-apply` button. Crossing the drag threshold invokes selection;
releasing over a destination invokes its enabled apply button. Both are the same
commands as explicit tap actions. The adapter briefly waits for Blazor selection
rendering and never enables an invalid target. Native HTML drag is suppressed.
The C# registry remains the authority for references, acceptance and commands.
Mouse can drag a row; touch/pen starts only from the select handle. Shared
`wwwroot/css/designer-drag.css` disables touch scrolling only on that handle,
preserving normal table scrolling. Source removal when a field dialog closes is
supported. Escape, pointer cancellation and window blur cancel the gesture.

| Source | Target | Command | Type check |
| --- | --- | --- | --- |
| Binding | Prompt | InsertPromptReference | Any catalog source |
| Binding | PresentationArgument | AssignBinding | Optional expected type; integers and floats share the number family |

Register one instance for the workspace. When a catalog snapshot is accepted, call
`SetCatalog(connectionId, catalog)`. A source calls `BeginBinding` with the symbolic
source, catalog JSON pointer, type, connection and revision. Actions are not binding
sources. The reference contains no rendered HTML or current measurement.
After accepting a field catalog page, call `SetFields(source, fields, connectionId,
revision)`. Parent field metadata distinguishes numeric array indices from string
object keys. Do not infer array indexing just because a pointer segment is numeric.

A target uses `CanDrop` to expose its action and `DropAsync` to execute it. The
registry validates the connection, source presence, catalog revision and optional
expected value type, then creates the registered command. The callback either
inserts `PromptText` without sending or applies `BindingExpression` to the selected
argument through the existing editor. Both mouse drop and the explicit apply
button call this method. A failed callback retains the selection. Clear the
selection on disconnect or explicit cancel.

The catalog must be read again after a catalog revision change before accepting a
previous reference. Field paths use the catalog's JSON pointer escaping. The
shared codec remains authoritative for expression and device compatibility.
Tree movement, condition operand routes and panel docking are not registered until
their actual commands are implemented. Adding a route requires updating this table
and its command, not teaching every component a new payload convention.

The independent [.NET 11 check executable](../../Interaction.Tests/NaCBORUI.Designer.Interaction.Tests.csproj)
links the production registry and references the real Core catalog types.
