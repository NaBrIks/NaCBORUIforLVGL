# Device Capabilities, Shared Style Service, and Bidirectional Codecs

[Русский](ADR_20261022_core_capabilities-style-service.ru.md)
Date: 2026-10-22. Status: accepted by direct owner request to implement the analysis results.

## Rationale

Editor, JS codec, and C++ checks had diverged. Global styles of the old `StyleRuntime` were not available to `ScreenRuntime`. Reverse conversion (decoding) of screens was absent, and `App.vue` simultaneously managed presentation, transport, and state.

The owner's new directive on global static, global dynamic, and screen styles refines the earlier restriction to global/screen scopes. It does not introduce general inheritance or an automatic garbage collector.

## Decision

- Firmware publishes `/api/capabilities`: pinned operation and type catalogs, actually compiled factories, available layout IDs, application resources, and active core/transport limits. The editor fetches this snapshot on connection and after device restart. The application must republish the snapshot if it modifies the resource/layout registry at runtime.
- Device capabilities narrow valid documents. Device checks remain: the client cannot prove in advance that any external style exists, that OOM will not occur, or that LVGL state altered by the application is valid.
- There is one application-owned `StyleService`. Static global styles are borrowed from the application; dynamic global styles have stable addresses; screen instances receive independent `StyleScope`s; node-local styles belong to the instance plan.
- `global:name` resolves the dynamic global style first, then static. `global-static:name` and `global-dynamic:name` select a specific tier; `screen:name` selects the current instance's scope. Unqualified lookup via the C++ API checks the screen scope first. Copy/merge still snapshot values and preserve the lifetime of borrowed arrays.
- Tree deletion precedes freeing its styles. On an external `DELETE`, plan cleanup is deferred to the next UI turn so that child object deletion completes. Reparenting an object to another parent does not transfer ownership: the runtime also deletes such remaining objects during teardown.
- By default, the screen scope is released. Caching requires `ScreenStyleRetention::Cache`. The cache holds named styles, not the widget tree. `cached_scope()` lets the application explicitly reuse a retained scope; automatic screen restoration or parsing-time savings are not promised. `trim_unused()` frees unattached entries; active `StyleHandle`s and scopes stay alive.
- Properties use paired adjacent encode/decode adapters and shared argument validation. JSON has a canonical form: lowercase hex colors, normalized enums and compound operations; percentages/`content`/`FR` preserve their meaning. The screen name is carried as `title`. The `caption` tag restores `Button.text` without guessing from a child `Label` name. Common operations are preserved explicitly.
- `App.vue` composes components. Device connection, command queue, style document, screen document, preview, and panel resizing have dedicated modules. Changing the address/boot ID cancels requests and readiness of the previous device.

## Evaluation of Proposed Mechanisms

Paired adapters are a common way to localize serialization rules. Their advantage is visible symmetry; their drawback is the need to separately define a canonical form for different equivalent encodings. This approach was chosen together with round-trip re-encoding checks and recovery of meaningful structure.

A screen style cache is useful when a screen reappears and memory permits, but it retains resources and requires explicit ownership. Therefore release-by-default with an optional cache was chosen. Automatic low-memory thresholds, LRU, profiling, and a failed-`malloc` handler are not implemented in this task. The service provides explicit `trim_unused` for future application policy in the UI context.

## Compatibility

Existing method and signature numbers are not reassigned; lock files are not rewritten. Catalogs were extended with value rules and authoring-format descriptions, so fingerprints changed. The editor requires a matching firmware catalog and does not consider an old device compatible based on HTTP 200 alone.

## Verification

JS tests of bidirectional conversions and capabilities, rebuilt native LVGL/TinyCBOR tests, dedicated `StyleService` checks, and an S3 build. Browser verification uses the site emulator; physical flashing and LCD testing of this version require a separate owner request.
