# Project: editor, firmware service, and API

[Русский](readme_projects.ru.md)

Owner decision from 2026-10-22. A Project is the shared unit of loading and saving: named screens, shared named styles, and the project manifest. The editor remains general-purpose; concrete native components come from the firmware catalog.

Addition 2026-10-23: a screen can be nested inside a container of another screen along with its own bindings and events. The initial page, allowed transitions, and retention policy are defined by normal node metadata; see [nested pages](readme_page_composition.md).

## Returning from preview to the MCU home screen

A dedicated home icon **MCU home screen** is available in the editor's top bar. It fetches the saved `manifest.entry` again from `ProjectService` and displays it via the existing `show` command, just like normal app boot. The startup screen from an unsaved browser draft is not used for this. This only switches the display: project files, settings, and local edits are untouched, and the current editor section remains open. A tooltip appears on hover; offline or while a project operation is in flight, the button is disabled.

Selecting a page in the editor does not change the MCU display even with **Auto apply** enabled. Only edits to the selected page automatically push a preview; switching tabs, connecting, reading a project, and changing preview mode send nothing. Queued unsent edits are canceled when leaving the page or changing mode. An already-started operation cannot be canceled on the device.

The **Preview on device** button explicitly displays the selected page in **Standalone** or **In container: …** mode. The mode is shared between browser and hardware preview; insertion sites come from the project graph. The saved project and its startup screen are not modified. Use the home icon to return to the saved startup screen.

## External project changes without reloading the browser

After **Open from MCU** or a successful **Save to MCU**, the editor tracks the saved project's revision on the current connection. Following a successful save or reset via the API, the adapter broadcasts a binary CBOR event `{v:1,event:"project_changed",revision:"…"}` to all clients on the existing `/ws` endpoint. The event is not a command ACK: it has no `id` or `ok`. Failed operations, unchanged revisions, previews, and `show` emit no storage-change notification.

Upon receiving the event, the editor refreshes `ProjectService` status and downloads the full project only if the revision changed. There is no periodic project polling. After `/ws` opens or reconnects, the revision is reconciled once to catch changes missed during disconnection. Events arriving during a download merge into a follow-up check so the latest change is never missed. Changes saved by another API client appear without reloading the page. The browser uses the shared `ProjectClient` and talks to the same MCU API. Connection `info`/`capabilities` polling remains independent link diagnostics and never triggers project polling.

Support is advertised in `capabilities.project.events:["project_changed"]`. Matching firmware is required for live pickup; against older firmware the editor notes this limitation. The WS notification is a signal to re-read the saved document, not a separate store or patch stream. Delivery uses `NaWServer`'s existing bounded queue; enqueue failure is logged without a separate retry queue. Manual status refresh remains available.

Automatic refresh preserves the selected page, node, and named style if they still exist. A deleted node falls back to selecting the root, and a deleted page falls back to the project's startup page. Preview dimensions come from the updated `screen.size`. This read neither saves the project nor triggers an LCD preview, even with auto apply enabled.

Local edits pause automatic replacement. If a notification of an MCU revision change arrives meanwhile, a conflict message appears on the **Project** page. The draft stays in the browser; it can be exported, then the MCU project can be opened explicitly. Saving against a stale revision is still rejected by the device with HTTP 409. Reverting local edits back to the baseline resumes revision reconciliation. Edits made while a download is in progress are also protected against overwrite by the late response.

Connecting alone does not open a project. Opening another file, explicit reconnect, changing the target address, or detecting an MCU restart stops tracking; a new session requires opening or saving the project again. Brief network loss without a restart keeps the binding intact. Unsaved `preview_project` does not change storage revision and is not pushed back into the editor automatically.

## Document and file

Authoring JSON:

```json
{
  "format": "lvgl-project-1",
  "manifest": {
    "id": "panel",
    "name": "Panel",
    "entry": "main",
    "requirements": {"screenABI": "<screen fingerprint>", "styleABI": "<style fingerprint>"}
  },
  "screens": {"main": {"format": "lvgl-screen-draft-1", "id": "main", "name": "Main screen", "size": {"width":800,"height":480}, "styles": {}, "root": {"id":"root","type":"obj","props":{},"style":{},"children":[]}}},
  "styles": {"accent": {"scope":"global","name":"accent","props":{"text_color":"#22cc88"},"attach":false}}
}
```

Actual fingerprints come from codecs/firmware capabilities; the example above shows the structure. A node uses a shared style via `styles:[{ref:"global:accent"}]`. Screen-local styles and object-local properties remain inside the screen document. The startup screen is set by `manifest.entry`. Optional `description` stores the project description.

`packages/project-codec` validates the entire project, shared-style references, name uniqueness, copy/merge cycles, and device capabilities. Shared-style order is resolved on the PC. JSON keeps the authoring form; CBOR stores a binary manifest and maps of named screen/style CBOR packets. Existing style ABI v2 and screen ABI v3 are retained. Bidirectional codecs return the canonical editable document. A project is not JSON text requiring parsing on the MCU.

Firmware resources (fonts, images, native implementations) resolve through existing registries. Bundling resource files themselves and composite component templates are not yet included. Bindings and events live inside screen nodes under `bindings`/`events` and save together with the whole project. Live sensor values and editor UI window preferences are excluded from the project.

## Inside the firmware

```cpp
// PROGMEM/const packet; source array must outlive the service.
lvgl_cbor::ConstProjectSource base(project_cbor, sizeof(project_cbor));
lvgl_cbor::MemoryProjectStore changes;
lvgl_cbor::DataRegistry data; // Register sources/actions before load_screen.
lvgl_cbor::ProjectService projects(base, &changes, {}, {},
                                  resources, resource_count, &widget_registry, {}, &data);
std::string error;
if (!projects.begin(error)) { /* report configuration/storage error */ }

// Inside the application's LVGL context. Source and shared styles are resolved internally.
lvgl_cbor::ScreenReply reply;
projects.load_screen("main", reply);
```

`ProjectService` belongs to the application. `load_screen(name,reply)` reads the resolved screen, creates an isolated shared-style context, executes the screen, and activates it. On creation error, the previous instance stays live. `preview(whole_project,screen,reply)` creates the same isolated instance from a draft without altering the saved project. All LVGL calls and service destruction run in the UI context. Storage reads/writes are serialized inside the service and never invoke LVGL.

One application-owned `DataRegistry` is passed as the last optional argument. It serves both named loads and previews; a replaced screen tears down its subscriptions and cancels queued events. In the UI loop, the application publishes committed values and calls `data.flush()`. There is no separate loader, project, or store for bindings. [Schemas, registration, and events](readme_bindings.md).

`read_screen`/`read_style`, `write_screen`/`write_style`, `remove`, and `reset` are directly available to firmware code. `save_project` commits the entire project in a single store operation. Executable documents must be compiled by the shared codecs; the MCU verifies the envelope, identity, bounds, ABI, and storage policy, without building a command tree or computing setter ordering.

Saving does not change the active display. To show saved state, the application calls `load_screen` separately. Changing the startup screen likewise does not switch the display immediately.

## Base and one changes layer

`ProjectSource` provides the base; `ProjectStore*` provides one optional changes layer. Lookup checks changes first, then base. A change replaces a complete screen or style. A tombstone hides a base entry; resetting the override restores it. Base packet payloads in PROGMEM are not copied to RAM: the index holds views and names. The file-backed base of the current adapter reads into a bounded buffer.

Storage options live in application code, not the browser:

```cpp
lvgl_cbor::ConstProjectSource base(rom_bytes, rom_length);
// Or: FileProjectSource base("/sdcard/ui/base.cbor");

lvgl_cbor::MemoryProjectStore changes; // until restart
// Or: FileProjectStore changes("/littlefs/ui/changes");
// Or: FileProjectStore changes("/sdcard/ui/changes");
// Or: nullptr instead of &changes — read only.

lvgl_cbor::ProjectPolicy fixed{true, false, false}; // replace, add, remove
```

The application mounts FS/SD, creates the directory, and chooses paths before `begin()`. The adapter contains no SD driver, selects no partition, and reconfigures no hardware. Custom sources/stores can implement the same interfaces.

`FileProjectStore(prefix)` uses `prefix.0` and `prefix.1`: generation number, byte size, checksum, flush/sync. The inactive generation is written first. If a new write is interrupted or corrupted, the loader picks the previous valid generation. Open/read failures are never disguised as an empty diff. Corruption of both generations or base-fingerprint mismatch raises an explicit error. Physical durability guarantees of specific media/drivers require hardware testing.

Storage holds the delta relative to base: modified documents, tombstones, description, and ordering. Exporting yields the full merged project contents. Changes are bound to the base fingerprint. A fully permissive policy allows uploading a different project ID into the same slot while preserving the ability to revert to base. A fixed policy preserves project identity and the permitted set.

## Editor

**Project** is the editor's first standalone page. **Open from MCU** and **Save to MCU** sit in the top panel; write medium and retention are shown persistently next to them. Below appear the MCU's saved project, permissions, base, and changes; extra media/catalog/limits expand inside the same panel. Subsequent sections hold working-copy settings/startup screen and whole-file JSON/CBOR actions. **Screens** opens screen management; underneath are individual screen editors. **Styles** opens project-wide shared styles. **Device** holds board technical details. Project management is not pinned across the other editors. Project file operations share the same optional `DocumentFiles` module as individual screen/style documents.

On the **Styles** page, the named style list sits on the left and the selected style's properties appear alongside it; the old top dropdown is gone. Add, copy, and delete are available via buttons and right-click context menu. A referenced style cannot be deleted until references are cleared; renaming updates node, shared, and screen-local style references.

**Right-clicking a screen tree node** selects that node and opens shared commands: add standard/native component, attach or detach a named style, move, and delete. Component insertion uses the exact same live catalog as the main list. The menu supports Escape, arrow keys, Enter, and Shift+F10. **Drag-and-drop** moves a node before/after a sibling or inside an `obj`/`button` container, highlighting the drop target. The root cannot be moved; cycles and dropping a parent into its own descendant are rejected. Every edit remains a draft change with the usual preview and explicit save behavior.

- "Open from MCU" reads the saved project into the editor's working copy without touching the display.
- "Preview on device" renders a full draft snapshot without persisting it. Auto apply performs only this step.
- "Save to MCU" explicitly writes the project into the configured changes layer without switching the display. For RAM stores, the UI indicates: until MCU restart.
- "Save file" downloads the whole project to the PC.

Connecting queries capabilities and service status; it never pushes a draft or overwrites it with the MCU project. Drafts persist in `localStorage`. Legacy separate screen/style drafts migrate into an initial project. HTML served from S3 and a local site share one API contract, yet maintain separate browser storages.

Opening from the MCU re-fetches component catalog, resources, and firmware limits. The Project page reports service permissions, base and changes layers (`kind`, `location`, `persistent`, `writable`, `state`), and the application-declared `media` list. `not-configured` means no driver/medium was configured in the app; `unknown` means no data available. Neither proves a physical SD card is absent. An empty media list means the firmware did not declare one. Read-only mode on the MCU does not prevent editing the working copy or saving it to a file.

`storage_info()` on a source/store can report the application's live status. File adapters accept a medium label as a second argument, e.g. `FileProjectStore("/sdcard/ui/changes", "SD")`. An optional media inventory is passed as the final service constructor argument. The service neither scans hardware buses nor picks a storage medium on the firmware's behalf.

## Optional HTTP API

Adapter `integrations/nawserver/project_api.*` wraps `ProjectService`. The application calls `process()` on the UI task. HTTP never calls LVGL directly. All operations go through `/api/project?action=...`:

| Method/action | Behavior |
|---|---|
| GET `info` | Project, `revision`/`baseRevision`, name lists, medium, persistence, and allowed operations |
| GET `read` | Complete saved CBOR project; `X-Project-Revision` matches those exact bytes |
| GET `screen`/`style`, `name` | Single named CBOR document |
| POST `begin` | CBOR: `intent`=`preview`/`save`, `size`, `revision`, `screen`; returns `token`/`chunkBytes` |
| POST `chunk`, `token`/`offset` | Next packet slice, up to 2048 bytes |
| POST `finish`, `token` | Completeness check; separate save or queued preview |
| POST `cancel`, `token` | Abort an in-progress upload |
| POST `show` | CBOR `{screen}`: show saved screen by name |
| POST `reset` | CBOR `{kind,name,revision}`: clear override; empty `kind`/`name` resets all changes |

Transport uploads an entire project split into bounded chunks because `NaWServer` limits request bodies to 4096 bytes. These are not object patches. Incomplete uploads and cancellations before `finish` are never published. One upload is accepted at a time with a 30-second idle timeout. Revision checking on save rejects stale editors with HTTP 409. Long previews are bounded by UI-task wait; if an already-started execution times out on HTTP, inspect state before retrying.

Default client `timeout` is 15 seconds. Only `finish` on explicit save uses a separate `saveTimeout`: 60 seconds by default, configurable in the `ProjectClient` constructor. Writing the catalog and multiple SPIFFS files can take longer than streaming the upload. Saving runs on the HTTP task; the server's 10-second UI-task wait applies to preview/show, not storage writes. Client timeout expiration or link drop does not abort an already-started commit; verify actual `revision` before retrying a write.

Shared `packages/project-codec/client.js` is used by both the browser and other API clients. Saving a single document through the client also runs as a full project transaction with revision checking and shared compilation.

## Modularity and MCP

`ProjectService`, codecs, and HTTP adapters stay shared. The browser runs no extra server and never persists a project merely on connect. The API delivers bounded CBOR transactions to the existing executor.

Designer works directly with the device's HTTP/CBOR API by default. On Windows, [the player's embedded MCP and Designer's external MCP](readme_mcp.md) are available separately.
