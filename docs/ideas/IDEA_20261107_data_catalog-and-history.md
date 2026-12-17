# Data Catalog, Dynamic Sources, and History

[Русский](IDEA_20261107_data_catalog-and-history.ru.md)
Status as of 2026-11-07: the first variant has been implemented per owner direction. Current API:
[guide](../readme_data_catalog.md), adopted decision:
[ADR](../adr/ADR_20261107_data_catalog-and-history.md). The original analysis is preserved below;
proposals for further extensions do not imply they are implemented.

Analysis date: 2026-11-07. Status: **proposal, not an implemented contract**.
This document compares the owner's requests against the current code. It does not authorize
rewriting the core, does not change the binding ABI, and does not claim hardware acceptance.

Recommendation: evolve the existing `DataRegistry`. It already provides a single catalog
of types and available actions, latest-value storage, and page bindings.
What is needed are richer descriptions, explicit catalog updates, and optional
bounded-memory history. A brand-new binding engine is not needed for this.

## What Already Works

| Requirement | Actual state |
| --- | --- |
| Shared data across all pages | The application owns a single `DataRegistry`; page instances own their subscriptions and events. |
| Scalar, struct, and array | `DataSchema` describes types, fields, and number/text/array bounds; undeclared fields are rejected. |
| Description and value together | `DataSource` holds name, schema, optional setter, and `title`; the registry stores committed/pending snapshots of that source. |
| Single catalog for UI/MCP | `catalog_json()` outputs the same registered schemas, writable flags, and actions; the catalog is included in `capabilities.binding`. |
| First render and return | The latest snapshot is stored independently of the page. On resume, the page re-subscribes and updates values. |
| Application commands | Actions and writes invoke registered handlers; the UI does not alter measurements via arbitrary external publish. |
| Windows history | The example itself stores 32 CPU/RAM/GPU samples and passes them as ordinary data; there is no universal history/averaging in the core. |

Sources of truth: [registry descriptions and API](../../include/lvgl_cbor/data_registry.hpp),
[storage, registration, publishing, and export](../../src/data_registry.cpp),
[binding lifecycle](../../src/screen_bindings.cpp),
[Windows SystemMetrics](../../examples/windows_player/src/system_metrics.cpp),
[bindings guide](../readme_bindings.md).

`publish()` stages a full snapshot replacement; `flush()` commits the batch before notifying
observers. Multiple publications to the same source before flush collapse into
the latest one. This is convenient storage for current state, not a log of all
measurements. Repeating the same number does not increment the value revision and does not trigger
an observer — this is specifically verified by [native tests](../../tests/native/bindings.cpp).

## Free Design via CBOR: Scope of the Promise

Layout, styles, page composition, navigation, bindings, and events are defined
by the project document. An agent can assemble a new screen without rebuilding application
logic, using the actually declared components, methods, resources, and data.

CBOR does not add new executable code. Native draw handlers, drivers,
undeclared resources, and new operations must be registered by the application.
For example, completely changing the internal geometry of a native speedometer is possible
only within its published parameters/methods or after extending
the component itself. There is no arbitrary drawing language in the current runtime.
This does not prevent building pages freely from existing components.

## One Clear Data Model

It is proposed to keep three responsibilities: source description, latest snapshot, and
widget binding. All data, including system and derived data, is visible through one
registry. A separate list of "special system bindings" is not needed.

```mermaid
flowchart LR
    P["Application adapter: id, value, time, quality"] --> R["DataRegistry: latest raw and derived snapshots"]
    P --> H["Optional: bounded history and filter"]
    H --> R
    R --> B["Page instance bindings"] --> V["LVGL component methods"]
```

The diagram shows a single registry instance. The history handler receives normalized
samples from the adapter before they collapse into a latest snapshot and publishes an ordinary
derived source into the same registry. There is no cyclic dependency or general-purpose
computation graph here. Transport tasks pass application-owned
data into the serialized context; the registry itself does not create threads.

For a simple periodic chart, taking the latest snapshot on a timer is acceptable.
However, the chart then shows the latest value available at the timer tick,
rather than every incoming packet. For period mean/min/max, the handler
must receive all counted incoming samples; a collapsed mailbox can no longer
recover them. UI rate and collection rate may differ.

### Source Descriptions

Keep a symbolic stable name, type, and write permissions. Extend the current
descriptor with bounded `title`, `description`, `unit`, and struct field
descriptions. If needed, add enum labels and period/freshness information.
This is one source of truth for value validation, the editor, and MCP,
rather than three parallel schemas. The external display name can be renamed;
this does not change the identity of the source.

Period metadata explains the data to the agent, but does not start a timer by itself.
A writable flag does not turn a measurement into a setting: setter and action are still
explicitly provided by application code. System time, network, and memory are declared
by the same means in their own adapters.

### Fixed Code and True Static Storage

For fixed sources, a declaration table near the provider code is convenient.
Currently `add_source` takes an owned description and recursively copies the schema.
`std::map`, `std::string`, and `shared_ptr` consume RAM even when declared
with `static`. Storage in Flash cannot be promised simply by moving
registration code into a global variable.

A first step can preserve the current owned storage and eliminate duplicate manual
data descriptions in other layers. A next possible optimization is immutable
POD/constexpr descriptors with field arrays and string literals, presented
to the registry as a read-only view. Their lifetime must be at least the lifetime of the registry;
dynamic descriptions must remain owned. That is separate work after
measurement, not a prerequisite for the proposed catalog.

## Dynamic Sensors and Settings

The current API can add a source in the UI context, but cannot remove or
replace its description. Catalog changes have no separate revision.
On S3, capabilities are cached and currently refreshed by widget catalog revision;
adding a `DataSource` alone does not trigger refreshing that snapshot:
[application integration](../../examples/s3_style_lab/main/main.cpp).

Proposed approach:

1. Add dynamic sources to the same registry with a stable identity
   from sensor configuration. Use the entity name/ID, not its list position.
2. A temporarily disabled sensor retains its description; readings become
   unknown/stale, and availability is explained explicitly. This allows designing
   the screen in advance without turning a brief link drop into deleting all bindings.
3. Perform actual source removal, type changes, and description release
   according to a defined lifecycle, in the same UI context. An old ID must not be silently
   reused for another sensor. In the first phase, when structural changes are rare,
   a coordinated project rebuild is acceptable instead of complex live repair of all
   live dependencies.
4. Introduce a separate catalog revision, tentatively `catalogRevision`: it changes
   when descriptions or composition change, not on every reading. Use it to refresh
   the existing capabilities snapshot and notify clients via the existing WS.
   Notification name and shape still need to be chosen; a catalog change does not equal
   a saved UI project change.

In current paths, an array is addressed by index. After removing and compacting a list,
`[2,"temperature"]` may refer to a different sensor. Lookup of an array element by
ID and automatic row creation do not currently exist. For a small number of sensors,
separate stable names are simpler; for a fixed array, stable
slots without compaction and an explicit ID are acceptable. Hundreds of separate sources must not be promised:
today the contract limits their count to 32, and raising the ceiling requires memory
verification. Keyed collection addressing is a separate future decision.

## History and Simple Processing

History belongs to data/application rather than to the chart. Leaving a page may
pause its bindings, but not accumulation needed by the application. Upon returning,
the chart gets the already existing history. UI demand can be used to gate
expensive formatting/export, but not to stop alarming or history
that must continue without an open screen.

For each enabled series, configure capacity, period, and gap behavior in advance.
Use monotonic time; NTP/clock jumps must not compress or
stretch an already recorded chart. For a uniform series, start time,
period, number of filled points, and gap flags suffice; a per-point
timestamp is needed only where irregularity truly matters.

A missing/stale sample is a gap, not zero. The first value does not backfill
all past history. A period with no valid incoming samples stays empty;
carrying forward the last value is allowed only as an explicitly chosen policy with
age control. The numeric value `-1` is not a universal gap
marker: it can be a real measurement. Explicit validity is needed,
converted to a specific chart's representation at the component boundary.

Minimal optional operations:

| Operation | Purpose and how it is bounded |
| --- | --- |
| Latest per period | Uniform chart with constant capacity; an unchanged value still produces a time sample. |
| Average per period | `sum/count` in the current interval; the average is computed over defined input samples, not over redraws. |
| Simple moving average SMA | Only when needed: a fixed window of valid samples/periods and known ring memory in advance. |
| Exponential filter EMA | Single state and smoothing parameter; for irregular inputs, account for elapsed time. Define reaction to a long gap explicitly. |
| Min/max per period | Preserves brief spikes that an average would hide; two bounds can be shown as separate series if the component supports it. |

For the first implementation, recording the latest value and one chosen
aggregator are sufficient. SMA/EMA/min/max do not have to be enabled for every source.
The handler output is an ordinary typed source; extra methods
such as "binding to average" or a separate chart protocol are not needed. The UI must
see series semantics and units via the catalog rather than guessing them from the name.

## Memory and Disabling Modules

Current [binding contract limits](../../include/lvgl_cbor/binding_contract.hpp):
32 sources and 32 actions, 16 struct fields, schema depth 4, up to 256 array
elements, up to 16 KiB per CBOR value, and up to 64 KiB for combined committed/pending
values in their CBOR representation. These are wire-data limits, **not a heap limit**.

Limits across layers also differ. In [DataApi](../../integrations/nawserver/data_api.cpp),
the `/api/data` command is limited to 4096 bytes, including the command CBOR envelope;
a 16 KiB internal value does not mean such a value can be written
in a single external POST. The HTTP transport limit may be smaller than the adapter limit,
so the minimum of active constraints applies. The 3584-byte limit on S3
applies to style-WS, not to these sources or the catalog. The current effective
HTTP boundary must be confirmed by configuration/testing, not inferred from the schema.
In the S3 configuration verified on 2026-11-07, the HTTP body limit is also 4096 bytes.

`DataValue` uses variant/map/vector/string. Constructing a value already
allocates memory before calling `publish`; then a temporary CBOR serialization is created
to check size. JSON export introduces additional trees
and strings. Receiving large CBOR also requires memory for the decoded tree.
Schema descriptions have depth/branching limits, but there is no separate total
metadata budget yet. These costs must not be presented as measured MCU usage.

New series should be stored in compact typed rings with a known upper
bound and without growth on every sample. Payload illustration: 120 `float32`
values take 480 bytes; two min/max bounds take 960 bytes. Bookkeeping state,
validity, alignment, the published snapshot, and codec buffers are counted separately.
There is no need to permanently keep another generic copy of the entire ring if it is
only needed for export; the specific adapter and lifetime require verification.

Enforce a budget on the number of series/points and total bytes before allocating new
buffers, and bound queues and traversals. Re-enabling must not retain
abandoned rings. When the history module is disabled, none of its buffers,
timers, subscriptions, or publications are created. Disabling a GUI page by itself does not mean
disabling the module. History in RAM does not imply Flash/NVS writes.

For real guarantees, separate persistent and peak RAM measurements on S3 are needed:
registration, catalog change, receiving values, exporting capabilities/data, full
history, opening/leaving a page, and disabling again. At this stage this is a
measurement plan, not published numbers.

## What the Agent Needs via MCP

Needs of the future built-in MCP are determined by existing services:
actual capabilities, selective data and descriptions, reading the project,
separate preview/save, and revision checking. This is a future native interface;
a remote intermediary no longer provides tools. Common codecs
stay in the editor and build tools. An offline catalog does not prove
the presence of sources on a specific firmware.

Extend catalog contents and updates while preserving existing APIs and
validation. Field/unit/series descriptions, availability, and current revision are needed,
not a new tool per sensor. Raw values are read by `get_data`,
descriptions by `get_device`; a disabled/unknown source does not disappear from the agent's
knowledge just because there is no first measurement yet.

Agent workflow: read actual capabilities and project, select data
by descriptions, build new pages/styles/bindings, compile with the common codec,
check preview, and only then save separately. Preview/save/data policies
remain independent; event diagnostics do not prove physical touch.
See [current MCP contract](../readme_mcp.md).

### "Registry of Registries" and Partial Delivery

Owner clarification: domain classifiers, selecting part of the catalog, and
compact output for a model with a small context are needed. This is useful as a **hierarchy
of descriptions inside one catalog**. Separate independent data stores with
their own publishing rules are not needed for this.

Proposed grouping by modules/domains: `system`, `sensors`, `settings`,
`actions`, then a small next level if needed. A group has a
stable key, short title, description, and count of available entries. A source
explicitly belongs to a group; there is no need to guess meaning from dots in its name. Its full
binding name remains the same regardless of how the catalog is browsed.
When the number of entries is small, the agent receives a flat list on request.
Grouping by itself does not save RAM of currently copied descriptors.

First, **the entire discovery response** needs to be bounded, and then the data catalog.
Current `get_device` with no arguments returns INFO and full capabilities:
widgets/their methods, styles, resources, data, and limits. Even a small catalog
of sources does not make this combined response small. Filtering only
`binding.sources` would leave the rest of the large catalog in the model's context.

Measurement of updated S3 on 2026-11-07: full `/api/capabilities` — **43,618 bytes
UTF-8**, serialized `binding` subtree — **1,180 bytes UTF-8**, containing three
sources and zero actions. This is a measurement of a specific firmware, not constant
protocol sizes. Token count is not derived from these bytes. It shows
why selectable parts of overall capabilities are needed, not just data groups.

The proposed top-level table of contents contains sections `device`, `widgets`, `styles`,
`data`, plus needed info about resources/project/limits. A brief device section
reports compatibility and display size. Components and methods are expanded by
type, styles by family/needed operations, and data by domain group and
source. Full contracts remain explicitly available when the task needs them.
These are selections of parts of existing metadata, not independent copies of their descriptions.

Delivery sequence for the data section:

1. A short table of groups with purpose and count of sources/actions.
2. A list of names, titles, and brief types in the chosen group.
3. Full schema/fields only for selected sources; values and history are requested
   separately. A large array of readings is not attached to every description.

Simple parameters for section/group/source, detail level,
`limit`, and maximum UTF-8 response size in bytes are sufficient. An arbitrary query
language is not needed. The limit must apply both to the list of groups and to the list of
entries; a single huge schema/record must not be silently truncated in the middle of JSON.
The response explicitly reports completeness, truncation, and how to continue. A large
source's schema can be expanded by field path without dumping the whole tree at once.

For a changing catalog, tie continuation/offset to `catalogRevision`.
If the revision changed between chunks, return an explicit requirement to re-read the list
rather than stitching together chunks from different catalogs. A complex eternal server cursor/cache is not
needed: revision and position for the current snapshot are enough. Specific parameter
names and continuation format are not finalized here.

There is no universal safe token count "for a weak model": it depends
on the model, tokenizer, already occupied context, and task. The backend gives a hard
guarantee in bytes and entry count; the host can additionally estimate tokens as
a hint, choose smaller chunks, and expand only needed details. Promising
a single constant capacity for all models would be a false guarantee.

Preferred approach: a section/entry filter in the existing API with the same serializer
used by the editor and MCP. Do not create a second catalog exclusively for
the agent or a separate tool per group/sensor. An acceptable intermediate
step is filtering the already retrieved catalog only in the MCP host. This immediately shrinks
model context, but **does not reduce** building the full response on the MCU, its peak
RAM, and network traffic; that boundary must be stated honestly at acceptance.

## Development Options

| Option | Pros | Complexity and limits | Decision to start |
| --- | --- | --- | --- |
| Extend current `DataRegistry`: metadata, revision, managed dynamic sources, opt-in history | One catalog and data path; existing bindings/codecs/MCP are preserved; can be rolled out incrementally | Current owned schemas and generic values continue to consume RAM; exact budgets needed | **Recommended** |
| ROM/constexpr descriptions plus owned descriptions of the dynamic part via a shared view | Reduces persistent RAM of fixed catalogs | Needs lifetime model, shared schema view, and savings measurement; `static std::map` does not solve it | After measuring a real bottleneck |
| Fully CBOR-described data-processing graph with arbitrary links | Maximum configuration of filters/derived sources without firmware changes | Cycles, evaluation order, invalidation, resources, and diagnostics become a separate engine | Defer; free page design does not require it |

## Patterns and Primary Sources

A current-state registry with typed publication and subscribers is an
established pattern. For example, [official Zephyr zbus](https://docs.zephyrproject.org/latest/services/zbus/index.html)
separates channels and observers, describes static and runtime channels, and
warns about message overwrite before a subscriber reads it. This confirms
the need to distinguish latest snapshot from a stream of all samples. The boundary
idea is borrowed, not a new dependency or Zephyr's threading model.

In LVGL 9.6, the chart already has point count, shift/circular modes, and a separate
marker for a missing point. See the [pinned public header](https://github.com/lvgl/lvgl/blob/v9.6.0/include/lvgl/widgets/lv_chart.h).
The path requested for comparison, [src/widgets/chart/lv_chart.h](https://github.com/lvgl/lvgl/blob/v9.6.0/src/widgets/chart/lv_chart.h),
in this version is a forwarding header. Its API does not make application history
persistent: data living only inside a deleted widget is
deleted along with it. The conclusion for our architecture is history ownership at the
source/handler and display at the component. That is an engineering conclusion from
ownership boundaries, not a promise of a finished `NaCBORUIforLVGL` feature.

## Proposed First Stage

1. Agree on a small model of metadata, groups, and stable identity without
   changing existing types/names and without rewriting screen bindings; describe
   compact and detailed delivery of parts of a single catalog.
2. Add `catalogRevision` and propagation of catalog changes to existing
   capabilities/MCP/editor, clearly separating it from value revision and project revision.
3. Describe disabling and rare rebuilding of dynamic sources; verify that
   an old screen does not receive readings from another sensor after reordering.
4. Separate out one optional bounded history/filter module and verify one
   series on system or demo data: constant number, gap, recovery,
   off-page collection, disabling. Introduce features only for needed scenarios.
5. Measure memory and only then choose ROM descriptors and further
   copy reduction. Document actual guarantees, not only CBOR bytes.

Names of new fields/APIs, wire compatibility, true removal rules, and a specific
chart adapter remain to be agreed. This document does not claim implementation of these
proposals; previously adopted ADRs are preserved without rewriting.

## Verification Rig: Windows First

Per owner clarification, the common runtime and future catalog/history changes are first
verified in real LVGL under Windows. Fixed and dynamic sensors
are generated in code through the same `DataRegistry`/CBOR input; the UI receives ordinary
project JSON/CBOR descriptions. S3 tests complement this loop with memory measurement,
network integration, and a real display backend. Having a Windows renderer does not
imply identical memory usage or hardware-acceptance coverage for all boards.
