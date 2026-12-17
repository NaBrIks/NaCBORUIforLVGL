# Shared formats and bounded CBOR presentation programs

[Русский](ADR_20261115_data_cbor-presentation-formats.ru.md)

Date: 2026-11-15. Status: accepted and implemented at the owner's request.

## Context

An application publishes typed values used by screens, web clients and potentially
headless indicators. Sources must not impose display text or one unit system.
Repeated components need shared formatting of several values without implementing
formatting logic in each widget. MCU memory and code size remain constraints.
Page subscriptions already exist; replacing them with per-component subscriptions
would add unnecessary lifecycle complexity for typical pages of about 20 rules.

This extends [data bindings and events](ADR_20261022_data_bindings-and-events.md) and
the [cursor executor](ADR_20261022-2_contracts_cursor-executor-v3.md). Existing
binding/event expressions retain their representation and behavior.

## Decision

1. Keep raw typed snapshots in application-owned `DataRegistry`. Numeric formats
   accept both integer and floating values; physical units and scale are explicit.
   Domain alarms may be computed outside the UI and published for all consumers.
2. Add named `formats` to project and screen documents. References use explicit
   `project:name` and `screen:name` scopes. Formats consume positional arguments;
   they do not name data sources. A node's `presentations` supply argument
   expressions and select the target's existing common or component-local method.
3. Represent a format as literal parts and numeric/scalar argument parts. Numeric
   operations run in this order: scale, offset, optional step rounding, optional
   clamp, precision, optional trailing-zero removal. Do not add localization or a
   formula parser. Keep the existing selectable `snprintf`, `to_chars`, and
   `streams` backends; use `snprintf` by default in ESP-IDF and Windows Player.
   Do not introduce a `{fmt}` dependency in this implementation.
4. Permit `select` to choose an entire format through literal qualified references.
   Reuse existing comparison, boolean and arithmetic semantics. Validate all
   branches when loading; evaluate only the selected branch. Color is handled by
   ordinary styles and component state, not by the text formatter.
5. Compile new presentation expressions on the PC to numbered CBOR commands.
   Execute their cursors without a persistent expression tree, then invoke the
   existing `execute_bound_method` dispatcher. Share operator evaluation with
   legacy bindings through a borrowed synchronous callback without owning callback
   allocations. Keep transformed measurements temporary; retain only the existing
   final-argument cache used to suppress redundant setters.
6. Store compiled project formats in the existing manifest CBOR and screen formats
   in the screen envelope. Share the project registry across page runtimes; keep
   a screen registry per page instance. Publish `presentation.version:1` in
   capabilities and reject unsupported devices during PC compilation.
7. Preserve one subscription per page. Record each rule's source dependencies and
   last committed revision. Scan the small rule list on notification, skip
   unrelated evaluations, and skip setters when the encoded result is unchanged.
   Dependencies are tracked by whole source, not object field. Inactive pages
   reconcile when activated.
8. Provide `ScreenRuntime::request_update()` and `ProjectService::request_update()`
   to schedule active-page reevaluation through the existing flush path. Do not
   observe registry changes automatically. Loading changed saved formats uses the
   existing `ProjectService::refresh()` reconstruction path.
9. Preserve declarative events and their deferred write/action path. A unit button
   writes a selection source; source publication triggers affected presentation
   programs. Clicking does not recompile JSON or overwrite the measurement.

## Bounds and error behavior

The [versioned contract](../../contracts/presentation-api-v1.json) fixes opcodes
and limits: 32 formats per scope, 32 parts per format, 8 arguments, 16 KiB of
format programs per scope, 4 KiB output, and 128 combined legacy/presentation
rules per screen. Existing manifest and screen packet limits also apply.
Validate CBOR structure, UTF-8, arity, depth, references and argument indices.
Registry replacement preserves the previous valid registry on failure.
Unknown inputs use configured fallback text. Execution errors use existing
diagnostics and do not replace the last successfully applied argument.
These checks are not a claim of immunity to arbitrary native bugs or allocation
failure; this work introduces no exception-based execution protocol.

## Alternatives and consequences

- Formatting in sources would mix application measurements with one presentation.
- Formatting separately in every widget would duplicate code and policy.
- A runtime format-string parser or `{fmt}` backend remains a possible future
  measured alternative; it is not needed for the selected bounded CBOR model.
- A transformed-value cache and per-component subscription graph are omitted.
  Recomputing small expressions is preferred to extra ownership and invalidation.
- Definitions are shared, but argument mappings and format-selection expressions
  are still repeated in authored nodes. Component templates are not introduced.
- The browser preview supports presentation evaluation. Authoring uses project
  JSON; a separate visual format editor is outside this change.

## Validation and scope

Extend the existing Windows demo with the Formats tab: 10 components, 3 arguments
per text result and 20 rules. Cover project/screen scopes, int/double, unit changes,
alarm state, unavailable data, explicit refresh and inactive-page activation.
Native tests cover malformed programs, lazy branches, transactional registry load,
selective evaluation of legacy/new rules and existing binding lifetime behavior.
JS tests cover compilation, roundtrip, bounds and numeric transformations;
Windows API/catalog regressions cover project persistence and live bindings.

Validation was Windows-only. S3 controllers were unavailable; no hardware build,
flash or MCU Flash/RAM measurement is claimed. The accompanying .NET migration
uses stable SDK 11.0.100 for Designer; the native Player remains C++/LVGL.

See the [usage guide](../readme_presentations.md) for JSON and test commands.
