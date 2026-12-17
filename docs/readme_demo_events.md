# Demo Project: Page Dimensions and Live CBOR Data

[Русский](readme_demo_events.ru.md)
Update 2026-10-28. The S3 example has an 800×480 display, a 28 px status bar, and a 44 px bottom
menu. The nested page area is **800×408**. Shared dimensions are defined
in `examples/s3_style_lab/project/shell.mjs`; `dashboard`/`radar`/`trip` use
`contentSize` and explicit layout of all components sized for this area.
Native components also have finite sizes, including internal labels.
This is an adaptation of the shipped demo, not automatic scaling of arbitrary
projects and not disabling scrolling to hide overflow.

`tools/project_image.mjs` generates the ROM base and project SPIFFS with these dimensions.
After building the application and SPIFFS, an explicit `deploy_s3.ps1 -UpdateFilesystem` flashes
both images; a normal application update preserves the previous changes layer.
For an existing project to receive the new layout, its saved layer must be explicitly
updated. Input Project JSON still preserves author edits.

## Generator and Bindings

Application-side `main/demo_speed.cpp`, independently of screens and web clients, generates
speed 0–180 km/h along a continuous cosine trajectory with a 24-second period.
`esp_timer` publishes samples at 25 Hz. The value is computed from absolute elapsed
time: a delay does not build up a backlog of catching-up measurements.

The main application's pattern is followed architecturally: a separate ESP event loop,
a copied CBOR payload, and broadcast delivery to multiple consumers. Code from the main
application was not copied and no dependency on it was added.

```text
autonomous timer -> CBOR -> bounded ESP event queue (4 frames × up to 192 B)
  -> UI dispatcher -> DataRegistry.publish_cbor("demo.speed") -> flush
    -> page instance binding -> reading_number -> needle rendering
    -> shared data_events adapter -> CBOR /ws -> browser runtime snapshot
```

The `demo.speed` source is a readonly struct `{kmh:number,unit:text,sequence:integer}`.
The needle retains fractional position. The `reading_number` method was added with local
opcode 260; the previous integer `reading` 258 and other numbers remain unchanged.
The generator has no knowledge of LVGL objects, their IDs, pages, or connections.

The source keeps publishing outside the page. On return, the binding activates
and takes the latest committed snapshot rather than restarting generation.

## Browser

The shared `main/data_events.*` adapter observes sources explicitly selected by the application
and after `flush` sends latest snapshots over the existing `/ws`:

```text
{v:1,event:"data_changed",source:"demo.speed",state:"known",
 revision:123,value:{kmh:42.125,unit:"km/h",sequence:100}}
```

This is a CBOR map, not a JSON string. `unknown` and `stale` states are transmitted explicitly.
Snapshots are coalesced, rate is capped at ten sends per second per source;
frame is limited to 3584 B. Under backpressure, the latest state is repeated.
Clock/network use the same mechanism without a separate protocol.

The editor performs one bootstrap `GET /api/data` on connect/reconnect,
then uses events. Runtime snapshots are separated from the authored project:
they do not save readings into the project, do not mark `dirty`, and do not trigger auto-apply.
Late HTTP responses, reset/reconnect, and newer events are guarded.
Expression parsing and formatting are taken from the shared codecs.

CSS preview updates supported text/numeric content;
for a native component it shows the current arguments of its binding in a generic
placeholder. Its graphics are rendered by real LVGL on the MCU; a separate speedometer
renderer was not added to the universal editor. Generic LVGL state/style commands
are not yet emulated in the browser.

Verification: [hardware and visual acceptance](reviews/REVIEW_20261028_examples_demo-layout-data.md).
