# Named Application Data, Bindings, and Events

[Русский](ADR_20261022_data_bindings-and-events.ru.md)
Date: 2026-10-22. Status: accepted development direction per owner mandate. Verified capabilities are listed in the guide and report.

## Rationale

An upfront known data catalog for the editor, scalars/structs/arrays, reduced manual setter calls, and dynamic design changes are required. Retained from earlier discussions are the unknown initial value `--`, persistent and screen-scoped demand, comparison against another value, and decoupling incoming messages from LVGL.

## Decision

The application owns `DataRegistry` and registers symbolic UTF-8 source names, bounded type schemas, permitted setters, and named actions. The catalog belongs to the firmware. A project selects among the provided capabilities; live readings are not part of the project.

A source publishes a whole snapshot of a scalar, object, or array. A path consists of string keys and numeric indices; dots have no special meaning. The registry owns the data and retains no references to short-lived CBOR. `flush()` publishes accumulated changes in a batch in the UI context.

Bindings are declared on a node. The PC resolves a common or local method name to an opcode. The MCU reuses the component handler selected at creation time. Binding arguments use replaceable storage rather than appending lines to the initialization buffer.

A bounded AST is sufficient: reference, literal, argument array/object, arithmetic, comparison, and selection. JavaScript, loops, user-defined functions, and timed scripts are not introduced. Conditional styling uses LVGL states and existing style rules. Common `state` and `flag` are appended to the end of the method space.

An LVGL event invokes a permitted action or setter. Arguments are copied, and execution is deferred until after returning from the callback. Programmatic widget updates do not trigger a write-back. Write rejection or pending writes keep the widget reconciled with actual data; the registry does not substitute desired state for actual data.

Screen subscriptions and deferred events are bounded by instance and object lifetimes. Persistent application demand is specified separately. Known-state and staleness are distinct; freshness deadlines are defined by the application.

The editor uses the common catalog and forms without branching on component names. The first version supports indexed paths and a whole array/object as a method argument. Automatic row replication and a full scripting language are out of scope for this decision.

## Consequences

- BLE/TPMS/GPS adapters are separated from UI and transport; a competing queue is not advertised as broadcast.
- The MCU receives no method descriptor tables and does not build a screen command tree.
- Adding methods changes the strict fingerprint. Stored CBOR is recompiled from the saved authoring project; previous numbers and ABI v3 are preserved.
- ESP/yabt/GPL dependencies of the optional BLE example do not leak into the independently written core.

See the [guide](../readme_bindings.md) and [contract](../../contracts/binding-api-v1.json).
