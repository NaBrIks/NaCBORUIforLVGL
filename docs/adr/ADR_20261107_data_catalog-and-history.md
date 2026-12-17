# ADR: Grouped Registry and Selective Data Catalog

[Русский](ADR_20261107_data_catalog-and-history.ru.md)
Status: accepted by the owner on 2026-11-07; reverse direction and styling clarified.

## Decision

Extend the existing application-owned `DataRegistry` with groups and rich
descriptions of sources, actions, and fields. Keep global symbolic names,
schemas, and committed/pending values in one registry. The group tree is a
classification, not an ownership tree and not a "registry of registries" with
multiple stores.

A common C++ implementation serves bounded pages of
`groups`/`sources`/`actions`/`fields`/`values`. HTTP uses the existing
`GET /api/data` with query parameters; host MCP wraps this API. By default,
summaries and a small volume are returned; a full selected schema is requested
explicitly. A truncated schema is not considered a valid response. Changes in
catalog membership have a separate `catalogRevision`; a revision conflict
requires repeating discovery.

Immutable `DataView` shares ownership of descriptions/snapshots and moves from
the UI context to HTTP. Mutable registry, setters, and LVGL stay in the
serialized UI context. Paginated `values` do not freeze values across separate
requests.

`DataHistory` is an optional module with bounded rings, application ownership,
an explicit monotonic tick, and ordinary readonly registry outputs. It can be
excluded from the build or disabled with ring release. History belongs to the
data layer and keeps accumulating when leaving a page. Binding pause applies to
the UI.

Reverse events remain the standard mechanism; do not introduce a separate global
disable flag. Writability is defined per source by its setter, and commands by
registered actions. The UI renders application-committed values and suppresses
feedback.

Design work is not limited to the data catalog. Through the same project API
and codecs, an agent can create styles, update a whole project, and attach
multiple named styles with `part`/`state` to a component. Do not build a second
theme engine or a separate MCP store. Verify custom schemes and three contrasting
demo variants on real Windows LVGL.

## Consequences and Boundaries

- One binding engine, one catalog, and the existing project APIs are preserved.
- Discovery can be scoped by domain, prefix, name, and schema branch.
- Checks and limits run before registration/export, though logical byte budgets
  are not claimed as a total heap limit.
- Metadata is currently copied into registry ownership; ROM descriptors are a
  future optimization.
- Dynamic registration is supported; unregister/replace schema are not added.
- Filtering of styles/widgets/resources is bounded on the host after fetching
  full capabilities; selective data queries run on the device side.
- General scripting, an event log of all measurements, and a new transport are
  not added.
- Android voice designer remains a plan; hardware execution is not claimed by
  this iteration.

Current parameters and examples: [guide](../readme_data_catalog.md);
results: [acceptance](../reviews/REVIEW_20261107_data_catalog-and-history.md).
