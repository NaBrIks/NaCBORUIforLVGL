# Data Registry, Selective Catalog, and History

[Русский](readme_data_catalog.ru.md)
The application owns a single `DataRegistry`. It holds source and action descriptions,
latest confirmed values, and groups for discovery. Pages own subscriptions,
bindings, and events. Rewriting the binding engine for the new catalog is not required.
Decision: [ADR](adr/ADR_20261107_data_catalog-and-history.md),
verification: [report](reviews/REVIEW_20261107_data_catalog-and-history.md).

## Description and Publishing

```cpp
using namespace lvgl_cbor;
DataRegistry data;
std::string error;
data.add_group({"climate", "Climate", "Indoor measurements", {}}, error);
data.add_group({"room", "Room", "Room sensor values", "climate"}, error);
auto temperature = DataSchema::number(-40, 125);
temperature.title = "Temperature";
temperature.description = "Latest measured room temperature";
temperature.unit = "C";
temperature.nullable = true;
data.add_source({"room.sensor", DataSchema::object({{"temperature", temperature}}),
    {}, "Room sensor", "Application-owned sensor snapshot", "room"}, error);
data.publish("room.sensor", DataValue::Object{{"temperature", 21.5}}, error);
data.flush();
```

In a production application, check every returned `bool` and `error`.
`add_group()` is called before registering its children and sources. An empty group
is valid for legacy registrations. Source names remain globally unique,
flat, and symbolic; the group tree is a classification, not a second value registry.
`DataAction` has the same `title`, `description`, `group`, and argument schema.
Schema fields support `title`, `description`, `unit`, `nullable`.
The source's setter determines `writable`; a description does not grant write permission by itself.

Adding sources/groups/actions after startup is allowed in the same UI context.
Their successful registration increments `catalogRevision`. The schema of a registered
name is immutable: this API has no removal or schema replacement. A disconnected sensor can be
invalidated or marked stale; significant configuration restructuring is done
by recreating the registry and runtimes that depend on it. Application references to the registry must
outlive pages, history, and adapters.

Descriptions are currently owned by the registry and reside in RAM. Zero-copy
ROM descriptors are not implemented. That is a separate possible optimization, not a promise of the current API.

## Types and States

| Type | Contents and usage |
| --- | --- |
| `bool` | State, permission, checkbox, switch |
| `integer` | Counter, index, enum as a bounded index; general JSON safe integer range ±(2^53−1) |
| `number` | Finite number with min/max: temperature, speed, voltage, load |
| `text` | Bounded UTF-8: name, IP as text, time, string identifier |
| `object` | Named declared fields; schemas reject extraneous fields |
| `array` | Homogeneous bounded arrays, including arrays of objects and arrays |
| `null`, `nullable` | Standalone null or allowed gap inside a typed value |

`NaN`/`Infinity` numbers are not transferable values. Pass exact large identifiers
as strings. Do not put files/images/streams into `DataValue`: use
ordinary application resources and their identifiers. UART/BLE/MQTT/sensor drivers live
in application adapters; the registry does not depend on how measurements are obtained.

`Known + null` on a nullable field is a known gap. `Unknown` means absence
of a confirmed value, `Stale` means an outdated snapshot. A missing optional field
or an index past the current array length is also returned as unknown. Selective output
of stale/unknown sends `value:null` together with the state. It does not present an old number
as current. A nullable value cannot be passed unhandled to a native method
that requires a mandatory number. See [bindings](readme_bindings.md).

`publish()` stages a full pending replacement; `flush()` first commits the entire batch,
then notifies subscribers. This is the latest state, not a log of all `publish` calls.
Repeating the same value does not create a new measurement revision.

## Selective HTTP API

The existing `GET /api/data` is used, with no new server or storage.
Without `kind`, it preserves the old full snapshot with diagnostics and command results.
Selective queries require an application version with `dataQuery` in `capabilities`;
older firmware without this protocol is not supported by a hidden fallback.
With `kind`, a single implementation `DataView::query_json()` handles requests:

| Parameter | Meaning |
| --- | --- |
| `kind` | `groups`, `sources`, `actions`, `fields`, `values` |
| `group` | For `groups` — child groups; for others — exact group of the source/action |
| `descendants` | Include subgroups; default `false` |
| `prefix` | Prefix of the symbolic name |
| `name` | Exact source/action; required for `fields` and non-empty `path` |
| `path` | JSON Pointer into schema/value: `/temperature`, `/devices/0/name`; empty path — root |
| `detail` | Full selected schema or selected compound value; default `false` |
| `offset`, `limit` | Offset and max entries; default `limit` 16, range 1…64 |
| `maxBytes` | Max JSON response in UTF-8 bytes, including envelope; 4096 default, 512…16384 |
| `catalogRevision` | Revision of the previous response for consistent catalog traversal |

A source summary includes type/constraints/units and field count without a misleading partial
`schema`. A value summary delivers a scalar directly, or size for a struct/array.
`fields` lists immediate child fields of the selected source schema;
for an array — one `[]` template with path `/0`, for a scalar — an empty list.
`~` and `/` in a field name are encoded as `~0` and `~1`. This is a query path;
`write_source.path` and expression paths remain arrays of keys/indices.

Neutral address example:

```text
GET http://device.example:5299/api/data?kind=groups
GET http://device.example:5299/api/data?kind=sources&group=climate&descendants=true
GET http://device.example:5299/api/data?kind=fields&name=room.sensor
GET http://device.example:5299/api/data?kind=values&name=room.sensor&path=/temperature
```

Response format — `lvgl-data-page-1`: `catalogRevision`, `revision`, `total`, `offset`,
`nextOffset`, `hasMore`, `items`. A response may contain fewer than `limit` items due to `maxBytes`.
Continue with the returned `nextOffset` and `catalogRevision`. When catalog composition
changes, a 409 `data_catalog_revision` response requires restarting traversal.
Values continue changing across requests: `catalogRevision` does not make
an entire multi-page traversal of `values` an atomic snapshot.

If even the first complete record does not fit — 413 `data_query_record_limit`.
Narrow `name`/`path`, omit `detail`, or increase the allowed budget.
Schemas and strings are never silently truncated. Parameter error — 400.

An immutable `DataView` is created on the UI task; HTTP reads its shared owned records.
It remains valid after `flush` and even after registry teardown, but does not allow
calling a setter. The adapter replaces the latest view along with its ordinary snapshot.
On S3, a catalog change also sends CBOR `data_catalog_changed` over the existing
WS; the editor refreshes metadata without replacing the project or discarding local edits.

## Catalog Clients and Built-in MCP

The application provides the selective HTTP API from the previous section. A client
first reads groups, then the needed sources/actions/fields and values with explicit
`limit`/`maxBytes` and `catalogRevision`. Partial responses do not replace atomicity
of a data snapshot and do not permit undeclared actions.

By default, Designer works with the device's HTTP/CBOR API directly.
On Windows, [the player's built-in MCP and Designer's external MCP](readme_mcp.md)
are separately available.

Styles and redesign remain ordinary `project.styles` and ordered `styles[]`
with part/state selectors. Saving and preview use `ProjectService` and common
codecs. Data does not restrict design to the current screen appearance; executable components,
methods, and resources are determined by the target catalog.

## Optional History

`data_history.hpp` is a separate module; the application owns its object and calls `tick` explicitly.
CMake flag `LVGL_CBOR_HISTORY`: OFF by default in the root ESP-IDF component,
ON in the Windows demo. Public `LVGL_CBOR_HAS_HISTORY` is 0/1; when OFF, the sampler source
is not compiled or linked. Without history, ordinary values, buttons, checkboxes, and events work.
No global switch for feedback events was added.

```cpp
#if LVGL_CBOR_HAS_HISTORY
DataHistory history(data, {2, 128}); // max channels, total points
DataHistoryConfig channel;
channel.source = "room.sensor";
channel.path = {std::string("temperature")};
channel.output = "room.temperature_history";
channel.group = "room";
channel.title = "Room temperature / 1 s";
channel.unit = "C";
channel.capacity = 60;
channel.period_ms = 1000;
history.add(channel, error);
history.set_enabled(true, error);
// In the serialized UI tick, after publishing latest inputs:
data.flush();
history.tick(monotonic_ms, error);
data.flush();
#endif
```

Check errors from `add`/`set_enabled`/`tick`. The constructor does not start collection automatically.
Maximum 8 channels, 1024 `double` points total, 256 points per channel; the application may
set smaller limits. The `history` array has fixed capacity and chronological
order, padded with leading `null` before filling. Output is an ordinary readonly source:
`{label,history,timeMs,periodMs,count,mean}`. `count` is filled time slots,
including gaps; `mean` counts only valid points, `null` if none exist.
`timeMs` is based on the supplied monotonic time, not calendar date.

A constant value is sampled by time. If `tick` is delayed, missed periods
become `null`; the latest value goes only into the latest elapsed slot.
Unknown/Stale/non-numeric input produces a gap; the application does not receive fabricated interpolation.
A non-increasing backward timestamp is rejected. Arbitrary reducers, per-publish
subscriptions, and restoration of past measurements are not implemented.

`set_enabled(false)` frees rings and sets outputs to Unknown. A normal `flush`
frees old committed values; externally retained `DataView` instances may extend their lifetime.
Re-enabling starts a fresh history. The demo uses 32 points with a 200 ms period,
source `demo.level_history`, toggle `demo.history_enabled`, and an example adapter
`demo.level_plot` to the native percent plot. These are ordinary bindings and events.
The standalone legacy `SystemMetrics` history for CPU/RAM/GPU remains part of the Windows example;
disabling the new sampler does not disable system metrics collection.

## Memory and Bounds

Defaults: up to 32 sources, 32 actions, 32 groups; overall metadata limits —
32768 bytes of strings and 1024 schema nodes. Title up to 128, description up to 512, unit up to 32
UTF-8 bytes. Schema max depth is 4, array up to 256 elements; remaining
limits are in the binding contract and actual capabilities. CBOR value up to 16 KiB,
total logical budget for committed+pending payloads — 64 KiB. Unknown payload equals
zero, so invalidation needs no extra byte even at full budget.

These budgets **do not equal total heap**. C++ containers, strings, callbacks, control blocks,
descriptors, and temporary JSON have overhead. A pre-size check
stops a large export before copying the selected tree; however, the final
`maxBytes` is a response limit, not an allocator. `DataView` pins immutable snapshots;
do not accumulate an unbounded list of old views. The simple API introduces no background GC,
separate registries per page, or separate storage for MCP.

Android remains a [plan](plans/PLAN_20261107_designer_android-voice-designer.md).
