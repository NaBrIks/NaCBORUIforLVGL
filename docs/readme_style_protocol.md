> Update 2026-10-22: the dispatcher and wire contract below have been replaced by [ABI v2](readme_fast_executor.md). The current tables contain only pointers keyed by signature; semantics and ordering are verified on PC. The descriptions of the earlier descriptors, MCU checks, `screen_layout.cpp`, and v1 compatibility below are implementation history. Style/instance lifetimes remain unchanged.

> Implementation clarification 2026-10-22: [shared service and bidirectional codecs](readme_runtime_services.md). `global-static:`/`global-dynamic:` select the layer explicitly. Default Flex values were fixed; shared value rules are used by both codecs and generated C++ validation. Grid arrays can be passed directly and receive their own storage.

# First Shared Style Runtime

[Русский](readme_style_protocol.ru.md)
Status: implemented experiment from 2026-10-21. The runtime operates on `lv_style_t` in LVGL 9.6.0; screen tree creation and bindings remain a separate track for now. The ESP32-S3 example displays one label and updates its styling over binary WebSocket.

## Unified Contract

Source of truth: [contracts/style-api-v1.json](../contracts/style-api-v1.json). It is a practical machine-readable JSON document: a single numbering version is shared by the C++ generator, reusable JS codec, and web editor. [Readable index tables](readme_style_indices.md) are generated from it.

Currently pinned are 138 methods in the **"Shared style · lv_style_t"** family and 28 signatures. Other families are not merged into it: command context selects the family, and each family has its own numbering. Only `shared` is implemented in v1.

Method and signature numbers are immutable: new ones are appended after the maximum assigned number; removed ones remain `retired` and are never reused. Changing a signature creates a new method. The generator checks the contract against `contracts/style-abi-v1.lock.json`; see the [full ABI rule](adr/ADR_20261021-2_contracts_append-only-style-abi.md). When upgrading from 9.4, all previous codes were preserved. The testbed still checks the exact contract SHA256, so numbering compatibility does not eliminate synchronous browser/MCU updates.

```c
uint16_t opcode = ((uint16_t)signature_id << 8) | method_index;
uint8_t signature_id = opcode >> 8;
uint8_t method_index = opcode & 0xff;
```

`method_index` is sequential across `shared`, not per signature. A single descriptor table specifies the expected signature, argument count, range validation, and typed call wrapper. A uniform wrapper signature does not mean casting original LVGL function pointers to an incompatible type.

The high byte is part of the numeric value, not the first byte of a CBOR byte sequence. Method keys have CBOR major type 0, unsigned integer. Canonical shortest integer encoding uses 1 byte for `0…23`, 2 bytes for `24…255`, and 3 bytes for `256…65535`. Thus a two-byte logical instruction often takes three bytes including the CBOR header. Keys are transmitted as integers, not digit strings.

v1 numbering is already frozen. Sorting the HTML reference does not change it. `node tools/style_contract.mjs` updates derived files; `--init` is a one-time import and will refuse to overwrite an existing contract. A new incompatible set requires a new version. `INFO` returns the contract SHA256; the web editor blocks sending on mismatch.

## Table Comparison

| Option | Method selection | Consequence |
|---|---|---|
| One table per signature | High byte selects table, low byte selects entry in it | Natural pointer types; more tables and larger footprint, indices repeat across signatures |
| Single table per family — current experiment | Low byte selects descriptor, high byte is verified | 128 sequential shared indices, unified traversal, wrappers preserve proper C types |
| Method index only | Descriptor already knows the signature | High byte is redundant; keys could be shrunk, but that is a separate format change |

With one byte each, 256 methods per family and 256 signatures are available. The second option was chosen to test the owner-proposed model in practice. Its Flash or speed advantage has not been benchmarked; it is not declared the final optimization. Expanding beyond 256 will require a new schema/version.

## Authoring JSON

```json
{
  "scope": "screen",
  "name": "demo",
  "copy": "global:base",
  "merge": [],
  "attach": true,
  "props": {
    "x": 60,
    "y": 100,
    "size": [420, 150],
    "bg_color": "#173344",
    "bg_opa": 255,
    "text_color": "#F6E9C8",
    "text_font": "montserrat_28",
    "border_width": 3,
    "border_color": "#36B58C",
    "radius": 12,
    "pad_all": 18
  }
}
```

Either the short property name or the full `lv_style_set_*` name selects one method. A single-argument method takes a scalar value; `size` takes `[width, height]`. Colors are `#RRGGBB` or an integer RGB value. Booleans are JSON booleans. Enums accept a numeric value or constant name; `|` is supported only for valid bitflag combinations. This is not an expression language.

Pointers are replaced by string names of application resources. The demo registers only the fonts `default`, `montserrat_20`, `montserrat_28`. Methods for images, gradients, transitions, grid arrays, and other resources are included in the contract, but can only be applied once a resource of the required C type is registered. Passing a raw address/arbitrary pointer or `null` is forbidden. A resource outlives all styles using it; `copy`/`merge` do not duplicate resource contents.

## Wire CBOR and Sequential Traversal

The envelope uses string keys `v`, `id`, `scope`, `name`, `copy`, `merge`, `attach`, `methods`. `methods` is a map with unsigned integer opcode keys and already converted values. JS stores it as a `Map` so keys do not become strings. Plain JSON does not support numeric map keys; diagnostic dumps of such a map are not editable source documents.

TinyCBOR walks method pairs sequentially without a DOM or building a full tree. For each opcode, the index, signature, type, range, and resource availability are checked; then the wrapper is called on a temporary style. This is sequential traversal over a **complete WS message buffer**, not streaming decode of an arbitrarily chunked transport stream. Envelope field lookup and validation perform extra passes over the same bounded buffer.

Map key order does not define priority. Overlaps such as `size` together with `width`, or `pad_all` together with `pad_left`, are rejected. Convenient composite methods remain genuine LVGL calls through wrappers, and their overlaps are listed in the contract.

## Names, Replacement, and Lifetime

Two namespaces: `global:name` and `screen:name`. First `copy`, then `merge` left-to-right, then own `props`. Each subsequent step overrides matching properties. A global style cannot depend on a screen-scoped one.

The command is a full replacement of the specified named style. Omitted old properties are removed. The new variant is first assembled into a temporary `lv_style_t`; on error, the temporary style is freed and the existing one is not replaced. On success, its contents are copied into the permanent slot preserving its address, followed by `lv_obj_report_style_change`. That provides logical atomicity for format/validation errors, not a recovery guarantee after an out-of-memory error inside LVGL.

`copy`/`merge` create a snapshot. Changing a source does not automatically rebuild derived styles. If a new composition is needed, resend it. Independent styles can be attached to objects via multiple LVGL calls; this demo uses exactly one attached named style on a single label, selector `LV_PART_MAIN | LV_STATE_DEFAULT`.

`attach: false` updates/creates an entry without switching the label to it. If that same entry is already attached, its change is still visible. `attach: true` replaces the attached demo style. Part/state flags and multiple attachments are not included in this first wire command.

The global dynamic scope holds 8 entries by default; the base `global:base` lives in the static layer and does not occupy a dynamic slot. Screen scopes belong to instances; the initial editor defaults to its own 8-entry scope. Screen scopes are freed after tree deletion. Optional caching and `trim_unused` are described in `readme_runtime_services.md`. There is no automatic GC or memory threshold. Therefore the current demo must not be presented as a complete screen manager. The application destroys the runtime **before** deleting its target object and keeps all resources alive.

## Limits and Transport

- LVGL is called only from the GUI context; the HTTP/WS task copies messages into a 4-packet queue.
- Core accepts input up to 8192 bytes; the current WS demo limits requests to 3584 bytes and responses to 4096 bytes due to the server limit. Up to 138 methods, up to 8 `merge` sources. Style names up to 31 UTF-8 bytes; `id` up to 47, resources up to 63.
- Definite-length CBOR only; duplicate keys, unknown fields, tags, trailing bytes, and invalid values are rejected. TinyCBOR depth is capped at 12.
- `/ws` accepts binary CBOR. The binary CBOR response contains `id`, `ok`, `applied`, `error`, `methods`, `contract_sha256`, `observed`, `echo`, `v`.
- A successful reply is produced after applying and running a synchronous refresh on the GUI task. `observed` contains actual geometry/colors/border, frame counter, and control RGB565 pixels from the last submitted framebuffer. `echo` is the original received packet; it is not a readback of computed LVGL properties and not proof of the displayed LCD frame.
- Queue overflow or an invalid WS message shape currently produces a text error; the editor shows it and application is not confirmed. Confirmation timeout is 5 seconds.
- Handlers do not require XML, `Subject`, or a scripting language. Bindings are not implemented in this iteration.

The demo is designed for a local testbed: HTTP/WS without authentication, and `INFO` enables CORS for the separate dev editor. After separate owner approval, the demo was flashed to S3 and verified through graphical fields; the owner confirmed the physical LCD change. See the hardware report.
