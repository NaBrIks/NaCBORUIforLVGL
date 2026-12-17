# Designer workspaces and editing boundaries

[Русский](PLAN_20261115_designer_workspaces-and-editing.ru.md)

Status: **closed** (Editor and Studio docking workspaces were implemented and later extracted into the standalone [NaCBORUIDesigner](https://github.com/NaBrIks/NaCBORUIDesigner) repository).

The first slice introduced Easy and Editor. The owner then requested Studio with
a central LVGL screen and the web editor's grouped inspector. Tool windows dock
on any of the four edges or float within Studio. Drag a group title or a single
tab. The outer guides dock to the frame. The inner cross joins tabs at its center
or splits the target group in the direction of the selected arrow. The shaded area
shows the proposed placement. Drop onto a tab strip to reorder tabs. The layout
stores nested splits, floating windows and tab selection. Project operations
live in the Project panel and draft actions sit beside the LVGL preview. Studio
uses the same working document and session as Editor.
It reads installed fonts from the target resource catalog and keeps unset
properties visible by default. The sections below retain the first-slice plan.

## Owner-approved direction

- All maintained .NET projects, libraries, demos and tests use .NET 11.
- Keep AI/manual collaboration simple: explicit operations and last writer wins.
  No merge workflow, conflict-resolution UI or new locking subsystem.
- Centralize draggable types, allowed targets, compatibility and dispatch in one
  [interaction registry](https://github.com/NaBrIks/NaCBORUIDesigner/blob/main/src/NaCBORUI.Designer.App/Interaction/README.md). Components
  must not invent their own transfer protocol or compatibility rules.

- Keep the shared JavaScript JSON/CBOR codec. Designer editing UI and document
  operations use Razor/C#. Windows and Android remain supported targets.
- Extend the existing Designer. The first requested scenario is the existing
  Formats demo screen: tree, label properties, arguments and conditions.
- Maximize modularity and justified reuse. Easy remains useful; dragging a binding
  into a prompt should also be available there.
- Explore two or three workspace arrangements, including TechnicalShell-style
  organization and a more advanced arrangement. Their names and exact layouts
  below are proposals, not additional approved product requirements.

## Verified starting point

Home composes Chat, Preview, Session and Bindings components. Settings has its own
components. DesignerSessionAdapter fronts the existing Core session and target
tools. The implementation adds a shared manual working document to this path.
BrowserToolsBridge runs shared JavaScript in BlazorWebView and supplies native HTTP.

The inspected TechnicalShell checkout provides AppShell, navigation, themes,
density and independent scroll areas. It is not an implemented docking/tree-editing
framework. This iteration migrates it to net11.0. It references Microsoft.AspNetCore.App.
Direct adoption in MAUI Android therefore requires a separate compatibility check;
the ASP.NET server demo is not a Designer host.

## Proposed workspaces

| Workspace | Composition | Purpose |
| --- | --- | --- |
| Easy | Chat, preview, catalogs available on demand | Describe and inspect changes |
| Editor | Fixed tree, preview and property panels, optional chat | Routine precise editing |
| Studio | Same tools with movable/tabbed panels and saved layout | Complex sustained editing |

Implement Editor first, retain Easy, defer Studio docking. Workspace mode controls
composition only. It must not select another project format, runtime, connection,
document copy or set of editing rules. Width/input adaptations are independent of
workspace mode. Navigation between application tasks and the document object tree
are separate concepts.

## Module ownership

| Area | Owns | Must not own |
| --- | --- | --- |
| Existing shared JS packages | Canonical codec, contract validation and existing value adapters | Designer panels, chat drafts, document selection |
| Core/Editing | One working document, revision, change generation and document edits | Razor, WebView handles, layout preferences, another codec |
| Existing session/target tools | Target connection and explicit read/preview/save through approved paths | A second HTTP/MCP client or project store |
| App/Components/Editor | Tree, properties, presentation arguments, format references and condition forms | Direct network access, CBOR generation, demo-specific rules |
| App/Components/Workspace | Easy/Editor/Studio composition and layout preferences | Editing semantics or target persistence |
| App interaction adapter | Pointer/keyboard/touch delivery and drag payloads | Another command engine |
| Vue frontend | Its own web editor UI | Razor dependencies or copied codec logic |

Start with folders in the existing projects. Extract assemblies only when there is
an actual second consumer. Reuse TechnicalShell appearance and suitable primitives
after compatibility verification; do not copy its server host or force the entire
shell into the existing app. Small DOM/pointer/canvas JS adapters remain legitimate.
Business editing rules remain C#.

## One document and mutation path

Read a target snapshot and revision into the working document. Each accepted edit
is a command against a specific document generation. Forms have local uncommitted
field buffers; applying a form validates and updates that working document.
Preserve unsupported/unknown JSON fields on round trip. An unsupported expression
remains visible read-only rather than being simplified or discarded.

Keep local edits, target preview and durable target save distinct. Switching modes
must not reconnect, apply, save or discard work. Keep whole-project save on the
Project destination as required by the existing project policy.

Owner refinement: the user controls AI/manual sequencing. Explicit reload replaces
the working document. Preview uses the current working document; save writes its
snapshot using the revision required by the existing API. Last writer wins.
Do not auto-merge, build conflict dialogs or synchronize another document store.
Keep ordinary errors visible on demand and reject results from an old connection.
An edit made during save remains dirty. Undo/history is outside this first slice.

## Drag and drop

Use one typed reference payload, with source kind, symbolic name/path, connection
identity and document/catalog generation as applicable. Do not drag rendered row
HTML or a transient measured value as the binding identity. Validate at drop time.

Receivers express different existing commands: prompt inserts a reference without
sending it; argument field assigns a compatible source/path; condition field sets
an operand; tree reorders or reparents a node after cycle/layout checks. Dragging
a panel is a separate layout operation. Each operation also has an explicit button
or selection command for keyboard and touch. Begin with binding-to-prompt and
binding-to-argument, not unrestricted canvas positioning.

## First implementation slice and acceptance

1. Read the connected project and capabilities through existing target tools.
   Add a working-document owner and ordinary API revision handling before editing UI.
2. Add the generic document tree and selection. Open Formats as a test fixture;
   never branch editor behavior on this screen name, node ID or data source name.
3. Show a selected label's ordinary properties and presentations. Show the three
   arguments in order, with source/path or expression. In the existing demo these
   are pressure, temperature and alarm mapped to text.
4. Show project/screen format references with explicit scope. Edit definitions in
   their owning scope, without copying them into every label. Make shared impact
   visible before applying a definition edit.
5. Edit existing select/comparison expressions structurally, preserving nesting,
   branch order and fallback. The demo selects project:metric, project:imperial or
   screen:kpa using demo.choice. State/style conditions remain separate from text
   formatting. Do not add a formula language or a C# runtime evaluator.
6. Apply through the existing shared validation/codec and preview on the existing
   Windows LVGL target. Durable save is explicit. Test a second ordinary label to
   prove the form is not demo-specific.
7. Add binding-to-prompt and binding-to-argument using the same reference model.

Properties/condition lists are dense aligned tables. Editing opens an explicit
compact form/dialog. Applying the form updates the working document, not target
storage. Existing permanent diagnostic controls remain available.

Verify round-trip preservation, missing/incompatible sources, malformed conditions,
failed validation without draft loss, shared-format references, stale revisions,
explicit AI/manual overwrite behavior, mode switches and late target responses. No S3 work required.

## Android acceptance

Use the same commands, document and Razor feature components. A phone exposes one
primary pane with direct switching and retained selection/drafts; a tablet can show
adjacent panes. Tables retain columns or horizontal scrolling, never become cards.
Touch targets remain usable, long press/drag does not steal ordinary scrolling,
and every drag has a tap-based alternative. Test Back, keyboard visibility,
orientation, pause/resume and cancellation of stale operations. Native network work
stays off the UI context. Windows acceptance does not establish Android acceptance.

## Out of scope for the first slice

No docking engine, floating native windows, plugin framework, arbitrary graph or
formula editor, new schema/ABI, alternate renderer, source-derived display strings,
automatic format watchers, new client/server stack, or hardware deployment.
Do not modify TechnicalShell as a side effect of Designer work. New capabilities
outside this slice need their own task; proposed Studio features are not a backlog
that an agent may implement automatically.
