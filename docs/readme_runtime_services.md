> Update 2026-10-22: the dispatcher and wire contract below have been replaced by [ABI v2](readme_fast_executor.md). The current tables contain only pointers keyed by signature; semantics and ordering are verified on PC. The descriptions of the earlier descriptors, MCU checks, `screen_layout.cpp`, and v1 compatibility below are implementation history. Style/instance lifetimes remain unchanged.

Current screen design: ABI v3, nested command stream with handler selection at creation time. See [cursor executor](readme_fast_executor.md). Descriptions of earlier wire maps below refer to the previous ABI; style keeps ABI v2.
# Connected Firmware Capabilities and Shared Services

[Русский](readme_runtime_services.ru.md)
Implemented on 2026-10-22. [Adopted decision](adr/ADR_20261022_core_capabilities-style-service.md).

## Device Capabilities

The editor requests `INFO` and `/api/capabilities`. The latter response contains:

- `style`/`screen` catalogs with fingerprints, operations, argument types, and enums;
- `availableWidgets` — IDs of factories actually enabled in the build;
- `layouts` — available algorithms, including application-added IDs;
- `resources` — actual names and C types of application resources;
- `limits` — active constraints on objects, depth, text, styles, and transport.

`runtime_capabilities_json(resources,count,limits)` uses the compiled factory tables. Core sizes are generated from the contracts; the testbed reports separate WS limits of 3584 bytes. The testbed snapshot is published before starting the HTTP server and remains immutable thereafter because its registries are constant. An application with mutable registries must update the snapshot consistently with the UI context.

Without a device, the generic authoring format is validated. Once connected, the selected firmware's resources, factories, layouts, and limits are also checked. The editor suggests the received fonts, widgets, and Flex options. References and state known only at runtime are additionally validated by C++.

An older device without a capabilities endpoint does not receive commands from the new editor. The `INFO` response is kept for diagnostics; a capabilities error is shown separately. This avoids having to reflash the board when working with the website simulator.

## StyleService

```cpp
lvgl_cbor::StyleService styles(resources, resource_count);
styles.register_static("theme", &application_static_style);
lvgl_cbor::StyleRuntime editor(target, resources, resource_count, &styles);
lvgl_cbor::ScreenRuntime screen(resources, resource_count, {}, &styles);
```

A single service must outlive its linked runtimes. Static styles and resources belong to the application. Duplicate registration of a static name is rejected; a dynamic entry can shadow a static one during a normal `global` lookup.

| Reference | Resolution |
|---|---|
| `global:name` | dynamic, then static |
| `global-static:name` | static only |
| `global-dynamic:name` | dynamic only |
| `screen:name` | current instance scope only |
| `name`, C++ API `resolve` | screen, then dynamic, then static |

Dynamic replacement preserves the `lv_style_t` address and notifies LVGL. Copying/merging creates an independent snapshot. When replacing a source Grid array, the snapshot retains the previous storage so its pointers remain valid.

To edit a screen-scoped named style, you can pass `editor.set_screen_scope(screen.style_scope())`. The application selects the corresponding target and scope explicitly. The editor's initial scope is preserved across replacements of its sample and is freed with its owner or when switching scopes.

The returned C++ `StyleHandle` retains the dynamic style. An application that attaches `handle.value` to an LVGL object on its own must retain the handle until the attachment is removed. The runtimes do this automatically.

## Deletion and Cache

A regular `ScreenRuntime` frees its scope on unload/replacement/owner destruction. External deletion of the root or its parent triggers cleanup on the next LVGL cycle after `DELETE` of child objects completes. All of these actions execute in the UI context.

```cpp
lvgl_cbor::ScreenRuntime cached(resources, resource_count, {}, &styles,
    lvgl_cbor::ScreenStyleRetention::Cache);
// After unload, the named scope is available to the application:
auto scope = styles.cached_scope("screen_id");
// Free only entries that are no longer retained:
styles.trim_unused();
```

Caching does not retain widgets and does not restore the screen automatically. The application can explicitly reuse the retained named styles. No automatic out-of-memory handler is installed; thresholds, LRU, and profiling are deferred.

## JSON ↔ CBOR

```js
import {encodeStyle,decodeStyle,normalizeStyle} from '@lvgl-cbor/style-codec';
import {encodeScreen,decodeScreen,normalizeScreen} from '@lvgl-cbor/screen-codec';
const bytes=encodeScreen(document,'request-id',deviceCapabilities);
const editable=decodeScreen(bytes);
```

Verified rule: re-encoding a decoded document preserves operations and data. The canonical representation may differ in formatting from the original: a function alias, color case, enum symbol, or default values are normalized. Screen name/title, button text, percentages/`content`/`FR`, resources, states, and shared operations are not lost.

Generic `decodePacket`/`decodeScreenPacket` return a wire `Map` for diagnostics and ACK; they do not replace the validating `decodeStyle`/`decodeScreen`.

CLI: `node tools/encode_screen.mjs input.json local/screen.cbor` and `node tools/decode_screen.mjs local/screen.cbor local/screen.json`.

## Website Modules

| Module | Responsibility |
|---|---|
| `state/lab.js` | Dependency assembly and state provisioning for components |
| `state/device-connection.js` | `INFO`, capabilities, device/`boot ID` change, cancellation of prior session |
| `transport/command-channel.js` | Single shared request, timeout, and response validation mechanism |
| `state/style-controller.js` | Style commands and readback |
| `state/screen-controller.js` | Screen compilation and commands |
| `component-preview-link.js` | Sample readiness in a specific session |
| `state/style-workspace.js`, `screen-workspace.js` | Authoring documents and persistence |
| `state/preview-workspace.js`, `pane-resize.js` | Preview settings and pane sizes |
| `App.vue` and shell components | Presentation and action wiring |

Style fields remain independent of connection and storage. Validation of an imported screen uses the same compiler as sending.

## Checks

`npm run contract:check`, `npm test`, `tools/test_native.ps1`, `npm run build`, `node tools/pack_assets.mjs`, `tools/build_s3.ps1`. The last command only builds the firmware.
