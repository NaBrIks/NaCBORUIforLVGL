# Data, Bindings, and Events

[Русский](readme_bindings.ru.md)
Common formats and conditional presentation: [guide](readme_presentations.md).


Implemented per owner instruction from 2026-10-22 in the common project after refactoring. Contract — [binding-api-v1.json](../contracts/binding-api-v1.json), decision — [ADR](adr/ADR_20261022_data_bindings-and-events.md), verified checks — [report](reviews/REVIEW_20261023_data_bindings-and-events.md).

## Where This Lives in the Common Project

The existing `ProjectService`, screen editor, and Project JSON/CBOR are used. On the "Project" page, connect to the MCU and click "Open project from MCU": along with the documents, the actual catalog updates. Then open the desired screen, select a tree node, and open the "Data & Events" section in its properties. Sources, struct/array paths, methods, actions, and argument types are selected via common visual forms.

"Preview on MCU" applies the draft without saving. "Save project to MCU" on the "Project" page saves the entire project, including node rules; the current picture itself does not change. JSON/CBOR files and MCP use the same codecs. In the S3 application, a single `DataRegistry` is connected to the existing `ProjectService` and direct screen endpoint; application data sources are registered by the application; the UI project contains no sensor transport implementations.

## Boundaries

```text
BLE / TPMS / GPS / application messages
  -> application adapter -> DataRegistry -> binding -> LVGL component method

LVGL event -> deferred call -> allowed action / setter
  -> publishing actual data -> binding
```

The adapter knows the packet format, not labels and layout. The binding knows the source name, path, and method, not the BLE packet. The project stores rules, not current readings. Data CBOR and screen CBOR are separate documents. An ordinary queue with competing readers does not provide broadcast delivery; the registry does not change its semantics.

## Catalog and Publishing

The application owns `DataRegistry` longer than screens live. Before loading bindings, it registers sources with names, schemas, and optional setters; actions have names, argument schemas, and handlers. The catalog is transmitted in the `binding` section of the `/api/capabilities` response. A measurement does not become writable just by being registered.

Schemas: `null`, `bool`, `integer`, finite `number`, `text`, `object` with named `fields`, bounded `array` with `items`. The root can be a primitive value, a struct, or an array. Array elements do not require new registry names. Size, nesting depth, and element count are bounded. Undeclared fields are rejected; a missing declared field produces unknown.

```cpp
lvgl_cbor::DataRegistry data;
std::string error;
data.add_source({"tpms", lvgl_cbor::DataSchema::object({
  {"pressure", lvgl_cbor::DataSchema::number(0, 20)},
  {"temperature", lvgl_cbor::DataSchema::number(-50, 150)}
})}, error);
data.publish("tpms", lvgl_cbor::DataValue::Object{
  {"pressure", 2.35}, {"temperature", 26.0}
}, error);
data.flush();
```

`publish` accepts a value owned by the registry; `publish_cbor` boundedly parses and copies CBOR. A whole snapshot replaces the previous one, including disappeared fields and a shrunk array. `flush()` publishes accumulated changes and recomputes dependencies as a batch: pressure and threshold are evaluated from a consistent state.

The registry and LVGL run in the serialized UI context. Other tasks copy short records into a bounded queue; the UI thread drains and publishes data. Pointers into freed payloads are not kept.

Demand is summed per source. Screen subscriptions disappear with objects; a persistent application token preserves demand across screens without hidden widgets. The adapter may skip unnecessary UI extraction, whereas alarming and control do not depend on a screen. Publishing is allowed even without demand. Persistence does not imply NVS.

| Data | Binding |
|---|---|
| Unknown | Text `--`; numeric/boolean setter is skipped |
| Known | Value is used, including genuine `0` and `false` |
| Explicitly stale | Treated as unknown |

A cache does not prove freshness. Sensor timeout and staleness threshold are defined by the application.

## Node Notation

```json
{"id":"pressure","type":"label","props":{"text":"--"},
 "bindings":[
   {"method":"text","value":{"source":"tpms","path":["pressure"]},
    "format":{"precision":2,"suffix":" bar"}},
   {"scope":"common","method":"state","value":[
     {"literal":4096},
     {"op":"gt","args":[
       {"source":"tpms","path":["pressure"]},
       {"source":"settings","path":["pressureLimit"]}
     ]}
   ]}
 ]}
```

The state mask is chosen from the current LVGL catalog. An ordinary `styleRules` selector or attached style changes appearance on that state. A separate dynamic-style engine is not needed.

`method` is an alias from the catalog; without `scope`, the component's local method is used; with `scope:"common"`, the shared object method. This disambiguates identically named methods. Two bindings to the same numeric method on one node are forbidden.

The PC resolves aliases to opcodes and builds top-level wire lists `bindings`/`events`. The target ID is taken from the node; it is not duplicated inside an authored binding. Moving preserves rules; deleting a subtree removes them. `bindings_version:1` versions the separate block; cursor screen ABI v3 and style ABI v2 are preserved.

Arguments of each binding are retained until the next successful call or object deletion. Frequent updates do not append strings/arrays into the initialization buffer. Subscriptions are removed, deferred calls are cancelled; a destroyed object does not receive a setter call.

## Expressions

| Form | Purpose |
|---|---|
| `{"source":"name","path":["field",0]}` | Path; without `path` — root |
| `{"literal":value}` | Constant |
| `[expression,expression]` | Compound argument/array |
| `{"object":{"field":expression}}` | Struct with dynamic fields |
| `{"op":"gt","args":[expression,expression]}` | Operation |
| `{"event":"value"}` | Read event value, only inside an event handler |

Operators: `eq/ne/lt/le/gt/ge`, `and/or/not`, `select`, `add/sub/mul/div/round`. `select` evaluates only the selected branch. `round` rounds halves away from zero, including negative values. Division by zero and non-finite results do not turn into zero. JavaScript, loops, user-defined functions, and timers are not executed.

A literal is wrapped explicitly: data with `source`, `op`, or `event` keys is not mistaken for a program. Its contents are bounded separately from expression node count. A path consists of strings and indices, not dot parsing: `app.items` with `[0,"value"]` means a field of the first struct in the array.

`format` produces scalar text: `precision`, `prefix`, `suffix`, `unknown`. Arbitrary printf formatting is not executed. By default, unknown produces exactly `--`, without units. An integer method does not accept fractions or overflow; apply `round` when needed.

The first version supports index paths and a whole array/object as an argument to a compatible native method. Automatic creation of array rows is not implemented. Parameters and forms are shared across all components.

## Events

```json
{"events":[{"event":"clicked","action":"app.items.clear","args":{"literal":null}}]}
```

```json
{"events":[{"event":"value_changed",
 "write":{"source":"app.collection.enabled","path":[]},
 "value":{"event":"value"}}]}
```

A widget adapter reads the event value: slider number, dropdown index, switch/checkbox bool, or textarea text. A native component provides an optional reader and metadata. `clicked` with constants works without a reader. Editor branches per component name are not added.

The callback copies arguments into a bounded queue; the application is invoked after leaving the LVGL event. Binding updates suppress feedback events. After a user change, the widget is reconciled with confirmed data even if argument bytes did not change: rejection does not leave an unconfirmed position.

The setter changes the actual setting/hardware and publishes the result. An asynchronous BLE request is confirmed by a GAP callback; a pending command is shown separately. Saving a setting to NVS is application policy.

## Optional HTTP Adapter

`integrations/nawserver/data_api.*` is separated from the core. `GET /api/data` returns an immutable snapshot of sources, state, revision, diagnostics, and the last eight command results. The HTTP task does not call LVGL and does not read the mutable registry.

`POST /api/data` accepts CBOR up to 4096 B:

```js
encode({kind:'action',name:'app.items.clear',args:null});
encode({kind:'write',source:'app.collection.enabled',path:[],value:false});
encode({kind:'event',node:'clear',event:'clicked'}); // LVGL diagnostics
```

`202 {queued:true,id}` confirms queueing. The command result appears in `commands`; hardware state appears separately in sources. There is no external measurement `publish` operation: only allowed action/setter. A diagnostic event does not confirm a physical touchscreen tap.

## Compatibility and Acceptance

An offline file preserves rules and is available for structural validation. A missing catalog does not invent sources and does not confirm compatibility. With an MCU connected, the actual catalog is used; unknown sources, paths, actions, and read-only writes produce explicit errors.

Common `state`/`flag` entries are appended without renumbering. When the strict fingerprint changes, stored CBOR is recompiled from saved JSON. Normal application firmware must not silently overwrite the filesystem.

Tests cover scalar/struct/array, unknown state, array shrinking, batched comparison, independent instances, deletion, failed replacement, frequent arguments, write rejection, loop suppression, and action from event. Real BLE data, logical LVGL events, and physical touch are documented separately.

## Groups and Selective Catalog, 2026-11-07

`DataRegistry` is extended with descriptions, groups, nullable fields, a separate catalog revision,
and a bounded `DataView`. MCP first reads groups/summaries and requests the needed
branch rather than the entire set of sources. Optional `DataHistory` operates independently
of page subscriptions; returning to a page gets the latest snapshot. Feedback events remain
standard, and `writable` is determined by the source. Details and limits:
[registry and history](readme_data_catalog.md).
