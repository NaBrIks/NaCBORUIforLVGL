# Verification: Grouped Data Catalog, History, and Windows MCP

[Русский](REVIEW_20261107_data_catalog-and-history.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


Date: 2026-11-07. Verified on real LVGL 9.6.0 Win32 and TinyCBOR 0.6.1. Scheme/values/pages are executed by the shared C++ runtime. The device was not flashed in this iteration; NTP was not changed. Android remains planned.

## Changes and Verified Boundaries

Extended the existing `DataRegistry`: groups, source/action/field descriptions, `unit`/`nullable`, separate `catalogRevision`, immutable `DataView`. Selection lives in a single C++ module; HTTP/MCP do not implement a second catalog. Added optional `DataHistory` with explicit `tick`, fixed rings, and ordinary readonly outputs. Events/writeback continue working without a new global switch.

`GET /api/data` without `kind` keeps the old snapshot. With `kind` — bounded query: 16 entries/4096 bytes by default, up to 64/16384. Schema and value are selected by group/prefix/name/JSON Pointer. Whole records, explicit 409/413, without truncating schema. MCP `get_device` is now concise, `get_data` is selective; legacy snapshot is explicit.

## Automated Checks

| Check | Result |
| --- | --- |
| npm test | 326/326 PASS |
| Real stdio MCP | 9/9 PASS |
| contract:check | PASS, previous ABI identifiers preserved |
| Production frontend build | PASS; Vite warns about chunk larger than 500 kB |
| Full native suite | PASS: styles/screens/services/graphics/events/project/bindings/composition/catalog/history |
| Windows Release, LVGL_CBOR_HISTORY=ON | PASS |
| Windows Release, LVGL_CBOR_HISTORY=OFF | PASS, module is not compiled/linked |
| Hidden previous Windows demo | PASS: 12 types, 4 palettes, writeback, JSON/CBOR, retention/reload/errors |
| Win32 resize | PASS: 5 sizes, 4 pages, parent bounds, no root scrolling/clipping |
| SystemMetrics | PASS: 32 logical CPUs, RAM, 3 GPU entries, bounded history, unavailable counter states |
| S3 with new NaWServer | Compilation PASS; no flashing and no new hardware acceptance |

A GPU entry does not imply that all PDH counters are present. The standard system test keeps `unavailable` as a skip; a separate strict `require-gpu` detected an unavailable counter on one adapter. Drivers/OS were not changed because of this.

Native regression checks include: independent catalog/value revisions, empty fields, JSON Pointer escaping, nullable vs unknown/stale, UTF-8 sizes, paging, direct C++ query validation, retained view after registry destruction. Found and fixed two cases: clearing Unknown at an exact full payload budget and a false 413 when emitting `null` for a large stale value. Preliminary size estimation checks text/compound values before creating an export copy.

`DataHistory` was verified on constant values, skipped periods, stale/unknown, recovery, large jump/backward time, negative/boundary numbers, overflow-free `mean`, and limits. At full budget, a failed `history_enabled` write keeps the previous sampler/confirmed bool; after freeing space, disabling succeeds. Turning off frees the rings; re-enable starts a new history. Unknown invalidation passes when the payload budget is completely occupied.

## Real Windows → HTTP Transport → MCP

Included `registry-demo.json` and `test-catalog.mjs` verify the catalog of a real C++ process through standard NaWServer and real SDK stdio MCP. Transport passes queries to native `DataView`; selectors/limits/catalog are not copied into JavaScript. JSON and CBOR are loaded by shared codecs/`ProjectService`.

Verified groups, selected schemas/fields, units, 512-byte pages, dynamic source registration, and 409 on stale revision. All 13 real widget descriptors are returned intact in separate queries (170–888 bytes, including opcode/parameters); querying style methods also returns executable signatures.

With history ON, 32 samples at 200 ms, `mean`, and changes in real pixels of the native chart are demonstrated. The chart area is compared, not just the full screenshot. Collection continues off-page. Real switch callbacks transition the sampler to 0 allocated points and back to a fresh 32. With compile OFF, there are no history sources and 0 allocated; regular values and events continue working.

Tests use hidden windows and process-local LVGL events. OS mouse/keyboard input is not sent. Local BMP/JSON/logs remain ignored, without publishing private paths, network addresses, or raw diagnostic data.

## Full Redesign and User Schemes via MCP

Added three schemes to `registry-demo`: `"Строгая классика"` (Strict Classic), `"Космическое будущее"` (Cosmic Future), `"Розовый пони"` (Pink Pony). Three states of real LVGL were inspected: labels/numbers are readable, components fit, colors, radii, and borders change consistently. Overall geometry remains stable. Classic radius/border 0/0, Cosmic 0/1, Pony 18/0; page instance is preserved. The Pony chart line has contrast at least 3. The button combines global role, screen geometry, and states; a late screen FOCUSED style overrides `outline_width` to 3 while preserving the remaining properties of the shared role. INDICATOR/KNOB are also styled by the scheme.

The `roleOverrides` extension uses ordinary properties and the shared style codec. An additional scheme with new ID `by_agent` loads without rebuilding; unknown roles and invalid style properties were verified. The original four-palette catalog remains compatible.

Created an arbitrary new design via real stdio MCP: `project.styles`, multiple `refs` on a component, `preview_project` → shared CBOR → native `ProjectService`. Verified real colors, radius, and chart line; a snapshot was taken and inspected. A nonexistent property was rejected before starting the preview transfer; current objects and their properties did not change. After a successful preview, the saved test project remains unchanged. No new `set_theme`/storage/renderer was added.

The application Appearance catalog and arbitrary project design are different layers: MCP styling is stored as ordinary project content, without automatically registering a new item in the separate Windows Appearance menu. Windows serves a persistent HTTP/WS endpoint through NaWServer.

## Documentation and Architecture

Responsibility descriptions for `e_registry`/`e_mcp`/`e_windows_player`/`e_http` were updated via SeMaps MCP and saved; `unsaved=[]` and `semaps check` without remarks. Links/geometry did not change. A fresh render is unavailable: no editor is open. Old PNGs were not replaced.

Current contracts: [catalog and history](../readme_data_catalog.md), [schemes via MCP](../readme_appearance.md), [ADR](../adr/ADR_20261107_data_catalog-and-history.md).

## Limitations

- Logical payload/metadata/`maxBytes` budgets do not equal total heap used. Old `DataView` instances may retain previous shared snapshots; do not accumulate them without bound. The real HTTP adapter replaces a single latest view.
- `catalogRevision` stabilizes the set of descriptions, not values between queries.
- Dynamic registration is supported; unregister/name-schema changes were not added.
- History is a latest-value sampler, not a recording of every publish and not interpolation of missed samples.
- Legacy `SystemMetrics` histories are independent of the new toggleable sampler.
- Widgets/styles/resources are bounded on the MCP host after a full capabilities fetch; selective data query runs in the registry. `get_contract` remains a full explicit read.
- Windows uses standard NaWServer for HTTP/WS and the web editor; a host check is not a hardware board check.

Public Markdown links checked without errors; canonical format verified for 20 modified/new C/C++ files, `git diff --check` without remarks. Heuristic search for known credential/local identifiers in sources and Git history found no matches; this is not a mathematical guarantee of absence of any secrets.

Verified Windows EXE installed into the standard local build directory (SHA256 matches the acceptance build). The `registry-demo` demo with three schemes was launched by the standard launcher: loaded, 800×480, without OS input emulation.
