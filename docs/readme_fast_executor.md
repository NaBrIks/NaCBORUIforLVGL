# Screen cursor executor v3 and styles v2

[Русский](readme_fast_executor.ru.md)

Owner decision from 2026-10-22: [ADR](adr/ADR_20261022-2_contracts_cursor-executor-v3.md). The PC validates the description and operation order; the MCU reads nested CBOR sequentially. The previous decision on shared signature arrays for components is replaced. For styles it is retained.

## Commands

| Opcode | Meaning | Argument |
|---|---|---|
| 0 | Create child component | Separate form `[0, type, body]` |
| 1 | Assign ID to current object | String |
| 2 | Create and attach inline style | `[selector, CBOR style-methods map]` |
| 3 | Attach existing style | `[selector, ref]` |
| 4 / 5 | Add / clear flags | Mask |
| 6 / 7 | Add / clear states | Mask |
| 8 | Scrollbar mode | Number |
| 9 | Scroll direction | Direction mask |
| 10…255 | Reserved common commands | Not executed yet |
| 256…65535 | Component-local method | Single CBOR value: scalar, array, or object |

Regular command: `[opcode, argument]`. The object type is not repeated inside the method code. Opcode 256 means text on Label and range on Bar; the current component's handler determines the meaning. In CBOR these are variable-length integers, not fixed two-byte words.

`root` in the screen envelope is a create command. For example, container → button → label (CBOR diagnostic notation):

```text
[0, 0, [
  [1, "root"],
  [0, 2, [
    [1, "button"],
    [0, 1, [
      [1, "caption"],
      [256, "Open"]
    ]]
  ]]
]]
```

Here types 0 = obj, 2 = button, 1 = label. The number in the type position and the command opcode live in different namespaces.

## Cursor traversal

`execute_screen` reads the outer create command. `execute_create` reads the type, selects the factory and handler, creates the object under the current parent, and runs `execute_body`. The body contains a sequence of commands. On opcode 0, a child is created recursively; at the end of its array, execution returns to the parent's next command. Commands after children are supported by the executor itself.

Cursor contract: the dispatcher reads the opcode; the selected handler consumes exactly one argument value and leaves the cursor right after it. The dispatcher closes the command array. For creation, the handler consumes the type and the body. `cbor_value_leave_container` advances the parent cursor without re-traversing the executed child body.

`src/widget_methods.inc` holds separate switch handlers for standard components and the factory/handler selection on creation. Method arrays and method descriptors no longer exist. `invoke_widget` is an optional template for directly calling a concrete C function after reading typed arguments. A complex handler can read CBOR on its own.

## Input CBOR validation

Normal `ScreenRuntime` validates the CBOR structure and depth, absence of tags, exact end of packet, and validity of envelope fields in a single pass before execution. Duplicate field names in the envelope are rejected. This pass caches the cursors of fields needed by the decoder. Composite arguments of standard methods and inline style maps hand back an already-advanced TinyCBOR cursor.

A single build supports both paths. Normal `ScreenRuntime::load` always chooses `ScreenValidation::Checked`. The application can pass `ScreenValidation::TrustedEmbedded` as an explicit load parameter for an immutable packet embedded in firmware. In a project, this property is set on `ConstProjectSource` and passed separately for each screen, including nested ones. Editor uploads, project previews, and file-layer changes use `Checked`, even when replacing a screen with the same name. Saving and the network protocol never carry the trust flag.

The trusted path skips the pre-scan pass in `ScreenRuntime`. Integer arguments passed through `invoke_widget` from an embedded screen are cast to the parameter type without range checking. For arguments from bindings and external screens, range checking is preserved. CBOR types, command structure, ABI, limits, and resource references are checked in both modes. `ProjectService` checks project structure and document identity when opening a container. Standalone style packets are also checked.

For text arguments, `invoke_widget` obtains the length from the definite-length string header. TinyCBOR returns the next cursor while copying, and LVGL receives a null-terminated C string.

Duplicate top-level keys are not searched for separately in trusted mode. TinyCBOR lookup returns the first match. In other decoders the selection could differ, so duplicates in a source document make packet meaning ambiguous. For generated packets, keys are already unique before flashing.

### Experimental firmware loading

For an explicitly trusted screen, `-DLVGL_CBOR_NAIVE_EMBEDDED=ON` skips the pre-check of the command array length and the key-set check of named style definitions. Both trusted modes locate fields via standard TinyCBOR lookup. The `root` cursor is passed directly to the executor without a separate full tree walk. Read errors, array end, ABI versions, handler indices, and resource references are still checked. The flag is off by default.

For comparison on S3, build the same `phases-os` scene three times. The normal build uses full validation. For standard trusted mode, set `NACBOR_BENCH_TRUSTED_CBOR=1`. For the stripped mode, additionally set `NACBOR_BENCH_NAIVE_EMBEDDED=1`. [S3 benchmarks](../examples/memory_bench/results-s3.md).

## Styles and ownership

An inline style in source JSON remains a `style` object, and additional selectors remain `styleRules`. The PC compiles them into separate command-2 blocks. The MCU passes the method map to `apply_style_methods`, then attaches the resulting `lv_style_t` to the current object. The common component dispatcher does not inspect the contents. Referenced styles are attached by command 3; named style definitions stay in the screen envelope.

Style ABI v2 is unchanged: 138 pointers in 28 arrays grouped by signatures. Style properties do not consume opcodes 1…255.

The input packet is not copied. There is no intermediate command tree on the MCU. The ownership tree holds live objects, IDs, children, and style/registration owners. Strings and points that may be borrowed by native code are kept until the instance is deleted. The cursor and parser are discarded after synchronous load/mount. On error, the partially created tree is destroyed and the previous screen is preserved.

## Custom components

```cpp
lvgl_cbor::WidgetRegistry registry;
lvgl_cbor::ScreenRuntime screen(resources, count, {}, &styles,
    lvgl_cbor::ScreenStyleRetention::Release, &registry);
registry.add({256, "my:meter", "meter-1", create_meter, execute_meter,
              compiler_catalog_json});
```

Registration is possible at runtime. Native type IDs are 256…65535; the name contains a namespace and colon. The type in a create command is `[256, "meter-1"]` or `["my:meter", "meter-1"]`. Name lookup runs only on creation. A live instance retains its immutable registration; `remove` forbids new creations without breaking existing objects. Native code must remain available until those objects are deleted. All operations are serialized in the UI context.

Handler signature: `bool execute_meter(lv_obj_t*, uint16_t method, CborValue& cursor, WidgetContext&)`. Local methods starting at 256 are described on the PC under `methods` with `opcode`, `alias`, `parameters`, and optionally `phase`. Signature indices no longer exist. Example: `examples/native_widget/meter.hpp` and `meter.json`. Its composite `reading` method takes `[42, "kPa"]`.

Capabilities publish the catalog for `encodeScreen/decodeScreen/normalizeScreen`. Common commands execute on custom objects as well. Generic argument fields and three native examples are described in the [native components guide](readme_native_components.md). The browser does not emulate the internal graphics of native code.

## Compilation, roundtrip, and migration

The source declarative JSON of standard screens is preserved. The PC validates it and the setter order, then `command-stream.js` converts the internal representation into commands. Order is given by arrays, so CBOR map key sorting no longer alters it.

The decoder restores declarative JSON from a compiler-produced stream. An arbitrary hand-crafted stream with repeated methods or parent commands after children can be valid for the MCU, yet unrepresentable in the old JSON format. In that case `decode` reports an error instead of silently reordering operations. The optional envelope field `captions` preserves the origin of generated `Button.text`; the MCU does not execute it.

Current contracts: `style-api-v2.json` and `screen-api-v3.json`. Screen packets of v1/v2 are rejected; they must be recompiled with coordinated browser and firmware updates. Older contracts remain historical.

Checks: `npm test`, `npm run contract:check`, `tools/test_native.ps1`. Native tests run real LVGL calls, returning to parent and sibling, empty body, maximum depth, bounds errors with rollback, style blocks, registration by ID/name, and lifetime safety of borrowed buffers.
