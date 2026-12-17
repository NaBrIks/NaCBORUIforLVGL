# Pages inside pages

[Русский](readme_page_composition.ru.md)

## Model

A page description can be displayed standalone or inserted into a container of another page. There are no special "main", "child", or "leaf" page types. The startup page is set by the project's `manifest.entry`.

A page instance owns its own LVGL objects, bindings, events, and child page instances. A parent owns the lifetime of its children. When deleted, child instances are torn down first, followed by the parent itself. Identical local node IDs in two instances are allowed: objects are distinguished by their instance. In a running composition, instances carry numeric IDs; page and data names remain symbolic.

The shared `DataRegistry` belongs to the application. All pages consume the named sources and actions declared by the application. Whether a page is on display does not dictate whether the application collects data or controls hardware.

## Initial value, pause, and chart history

A source stores its last published snapshot. When an instance is created or resumed, its bindings receive the current values immediately without waiting for a new external event. If a value has not been received yet, an unknown state such as `--` is shown.

Pausing bindings stops updates to a specific view. It must not automatically stop the underlying source. For example, leaving a BLE page does not stop scanning.

For a continuous chart, the source must store a bounded measurement history, such as a ring buffer, and expose a snapshot of it. A reopened page restores the chart from history. If a source only provides the latest value, missed points cannot be recovered. A widget cache alone does not solve this: a chart that only appends points inside a UI setter misses points while paused. History length, sampling rate, and gap recovery belong to the application; no generic time-series database is added to the UI core.

## Instance retention

| Policy | After selecting another page |
|---|---|
| Release | The instance is destroyed; recreated on return |
| Cache | The instance is paused and kept in a bounded cache; least recently used may be evicted |
| Retain | The instance is paused and kept until the owning composition is destroyed |

All policies instantiate a page on demand. Retaining does not preload all pages up front. Unsaved user state that must survive instance destruction is stored by the application.

Pausing covers bindings, queued events, and native components that support it. Resuming applies the current data snapshot. Events queued before leaving a page must not execute after returning.

On explicit loading or previewing of a new project, the entire old composition along with its cache is destroyed. There is no complex revision-keyed cache reconciliation. Saving the project itself does not switch the display: the existing preview/save separation is preserved.

## Sizing

The container defines the available area. In fill mode, the nested page root receives that area; Flex/Grid and its child sizes work normally. In design-size mode, the size from the page description is preserved. Preview zoom scales only the image inside the editor.

Scrolling is configured through ordinary container properties and flags. Nested preview helps inspect layout results; no separate complex auto-overflow-fixing subsystem is introduced. Browser preview is approximate, especially for native graphics; final verification must run on LVGL/MCU.

## Authoring in the editor

In node properties, enable **Page container**. Add allowed pages, choose a retention policy for each, select the initial page, and set sizing: **Fill container** or **Design size**. On a button's events, select navigation to a page of that container. A tab receives `CHECKED` while its target page is selected; appearance is configured with a regular state style rule.

The Project page displays the graph of allowed inclusions. In screen preview, the **Transitions** checkbox lets you switch nested pages inside the browser only; it triggers no application actions. The **In container** mode turns W/H into the viewport dimensions while retaining the document's design size, letting you inspect clipping and scrolling ahead of time.

The design size lives in `screen.size.width/height` and travels with the page in JSON/CBOR. In standalone viewing, the browser automatically uses the selected page's size; resizing it updates the preview immediately. In that mode W/H edit the document itself. No extra device-resolution field is needed.

The preview toolbar offers a shared browser-and-MCU selector: **Standalone** / **In container: …**. For the latter mode, the editor finds real paths from the startup page to the selected page through `view.pages`. If multiple insertion sites exist, each is offered separately, showing the full parent chain. For a page not yet reachable from the startup composition, its declared direct containers remain selectable. The list is bounded to 32 paths and the existing composition depth limit.

For in-container preview, `view.initial` is changed only in a temporary copy of the project along the chosen path. Container dimensions, `sizing`, styling, bindings, and events remain normal project data. The tree and property inspector continue editing the selected nested page. W/H refer to its design size, while the canvas label reports the outer composition size. Selecting a page or preview mode sends nothing to the MCU; **Preview on device** sends explicitly, and **Auto apply** sends after edits to the selected page.

Standalone hardware preview of a page whose size differs from the LCD wraps it in a temporary root page of display size with `view.sizing: design`. Its contents keep their design dimensions and overflow scrolls. The S3 application advertises actual resolution in `capabilities.display: {width,height}`; against older firmware, the project's startup page size is used. The wrapper counts toward total instance/depth limits and is never persisted to the MCU or draft.

In **Standalone** mode, the arbitrary-area check **Custom viewport size** remains available. Initially it adopts the current page size, then W/H adjust only that viewport. **Design size** is default so overflow is visible. **Fill container** tests filling the viewport with the page root; contents are not scaled as a whole. **Page size** and selecting another page return to regular viewing. This is a browser-side aid; the MCU always uses the chosen shared mode. "Auto" zoom merely fits the image into the editor panel.

When opening a project from a file or from the MCU, the editor selects its `manifest.entry` even if that page appears last. Changing the startup-screen dropdown itself does not interrupt editing another page. In the test-bench project, the tabbed shell is named "Shell · time, network, and pages" (`shell`).

MCP reads live instances via `get_project_status` and triggers configured navigation via `send_event` with a local `node` and, where needed, numeric `instance`. See the [MCP guide](readme_mcp.md).

Minimal node and event descriptions:

```json
{
  "view": {
    "pages": [
      { "screen": "overview", "retention": "retain" },
      { "screen": "details", "retention": "release" }
    ],
    "initial": "overview",
    "sizing": "fill"
  }
}
```

```json
{ "event": "clicked", "navigate": { "view": "content", "screen": "details" } }
```

`content` is the local ID of the node carrying `view` within the same page. Initial recursive inclusions are rejected during project compilation; a cycle triggered at navigation time produces a fallback placeholder. Current shared limits: depth 8, up to 16 simultaneously live instances, and 2 inactive cached pages. Retained and nested instances count toward the total limit. Actual limits are reported by `capabilities.composition`.

The instance limit applies to a single composition. When replacing an entire project, the new root is built alongside the old one first so the current screen survives a failed load. Thus during replacement, memory is temporarily required for both compositions.

In CBOR, composition is carried via metadata `views_version: 1` and `views` alongside the existing screen v3 command stream. The command ABI is not replaced. `/api/project?action=info` reports numeric `display.instance` and container states `display.views`; diagnostic `/api/data` events can identify a numeric `instance` alongside the local `node`.

## Refreshing after edits

Saving the project alone does not update the display. `ProjectService::refresh()` and `POST /api/project?action=refresh` with an empty CBOR map recreate the displayed root from the saved project and restore active nested pages. A route is identified by the container's local ID and selected page name at each level. Therefore identical node names and reusing one page across different containers do not mix selections; old numeric instance IDs do not carry over.

If a container was renamed or the selected page is no longer allowed inside it, the new `view.initial` is used. If the displayed root is deleted or project identity changes, the new startup composition is used. If preparing the new root fails, the previous displayed composition remains. Only active routes are restored: objects, widget state, and inactive cache are recreated from scratch. Explicit `load_screen` / `show` and preview keep normal initial-composition semantics. Refresh neither persists previews nor introduces a revision-keyed cache.

## Navigation error

The selected tab stays selected. If its page fails to instantiate, the content area displays a simple placeholder with a red cross. Old content is never disguised as the new tab's content. Switching to another page remains functional.

## Top status bar

The clock and IP bar uses regular page components with bindings. Named sources `system.clock` and `system.network` are provided by the example application. Networking, SNTP, and timezone handling are outside the portable UI core.

Before the first confirmed sync, the time is unknown. After losing network connectivity, an already-synchronized clock keeps ticking; sync state and age are exposed separately. The screen does not trigger NTP requests each time it refreshes the clock text.

The example uses standard ESP-IDF/lwIP SNTP and three server names with its built-in failover when unreachable. The list is not polled by a custom UI loop. Primary server is set via `STYLE_LAB_NTP_SERVER`, timezone via `STYLE_LAB_TIMEZONE`; those are application settings, not page settings.

Per latest owner instruction, the default primary server is `ntp1.yandex.ru`, with backups `pool.ntp.org` and `time.google.com`.

Bench-local settings can be placed in ignored `examples/s3_style_lab/main/system_status.local.hpp` using those macros. Time confirmation comes from SNTP; having an IP or a plausible RTC date alone does not mean synchronization succeeded. Uses the [ESP-IDF asynchronous system time service](https://docs.espressif.com/projects/esp-idf/en/v5.4/esp32s3/api-reference/system/system_time.html).

If `syncing` persists, verify internet access from the controller itself: Wi-Fi, IP, and DNS may succeed even when external access is blocked. A plain HTTP request can reveal a captive portal page. [Verification method and result](reviews/REVIEW_20261023-3_network_ntp-time-sync.md).

## Verification

Describing the model is not a hardware acceptance report. Test, browser check, and firmware verification results are recorded separately after implementation completes.
