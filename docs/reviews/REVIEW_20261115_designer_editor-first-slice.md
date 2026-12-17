# Designer Editor first slice — 2026-11-15

[Русский](REVIEW_20261115_designer_editor-first-slice.ru.md)

## Implemented

The existing .NET 11 MAUI Designer now has Easy and Editor workspaces sharing its
connection and components. Editor owns one working JSON document through Core.
It reads a project explicitly, shows its screen/component tree, edits scalar
properties, presentation arguments, nested conditions and project/screen formats.
Unsupported complex data remains read-only and is preserved. Shared format
references are counted in their scope. The existing JS codec validates/compiles
the document and existing target tools preview/save it.

AI/manual operation remains last writer wins, with explicit reload, preview and
save. No merge interface or new synchronization subsystem was added. Save uses
the target protocol's current revision. Connection checks and short atomic local
snapshots protect against stale responses and concurrent JSON traversal.

The interaction registry owns source/target rules. Pointer delivery uses one
delegated JS adapter invoking the same select/apply commands as touch/keyboard
buttons. Current routes are binding to prompt and binding to presentation argument.
Typed paths preserve array indices versus numeric object keys. Studio docking and
moving/creating tree nodes remain outside this slice.

## Verification

- Windows App built for net11.0-windows10.0.19041.0 with SDK 11.0.100, no errors.
  There are 14 BL0016 JS interop warnings, including three in the new dialog helper.
- Core suite passed, including document preservation, editing, atomic snapshots,
  target tool routing and last-writer save behavior with mock transport.
- Interaction registry: 24 checks passed. Pointer adapter: 5 event-level tests
  passed, including delayed Blazor rendering, disabled targets and touch scrolling.
- Existing native Windows demo: read_project, status and validation checked through
  existing tools. Live Designer loaded Formats, selected a label and displayed
  three arguments, nested format conditions and common state presentation.
- Live shared format edit: changed project:imperial pressure decimals from 1 to 2.
  Preview updated all ten labels from 34.1 psi to 34.08 psi. No persistent save
  performed. Reload/preview restored the saved definitions afterward.
- Live mouse drag inserted demo.choice into an Easy prompt without sending and
  assigned it to a label argument in Editor. Explicit select/insert also worked.
  Reload discarded the test argument change. Designer was left on Formats with
  the label inspector and actual LVGL preview visible.
- TechnicalShell library and demo were migrated to net11.0 and built successfully
  in their owning checkout. Its agent instructions now require .NET 11.
- Whitespace check passed. No commit, push, S3 access or flashing performed.

## Limits

Android layout uses the same Razor features with phone pane switching, larger
touch targets and explicit alternatives to dragging. Android build attempt stops
with NETSDK1147 because the SDK lacks the android workload. APK/device behavior,
Back, rotation, keyboard and real touch have not been accepted. Narrow layout
behavior is not claimed as visually verified by this Windows run.

Persistent save was tested through Core transport mocks, not by changing the live
demo's stored project. Adding arbitrary component properties, editing unknown
expression shapes, docking and general node rearrangement are future work.

See the [workspace plan](../plans/PLAN_20261115_designer_workspaces-and-editing.md) and
[interaction contract](https://github.com/NaBrIks/NaCBORUIDesigner/blob/main/src/NaCBORUI.Designer.App/Interaction/README.md).
