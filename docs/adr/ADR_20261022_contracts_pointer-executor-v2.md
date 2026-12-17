# ABI v2: Signature-Keyed Pointer Arrays and Verified Code

[Русский](ADR_20261022_contracts_pointer-executor-v2.ru.md)
Status: accepted by direct owner instruction on 2026-10-22.

The owner clarified the model: the PC validates and compiles the description, and the MCU fast-executes the ready code. The owner separately permitted breaking the old ABI to avoid retaining sparse tables, and required runtime registration of native components.

This decision supersedes the single descriptor table choice in ADR_20261021_contracts_style-opcode-contract.md and the v1 retention requirement in ADR_20261021-2_contracts_append-only-style-abi.md. The original v1 ADRs and contracts remain historical documents. The current contracts are style-api-v2.json and screen-api-v2.json.

## Execution

The operation `(signature << 8) | index` selects a dense typed array by signature and a position within it. Each array element is strictly a function pointer. When the C signature matches, the LVGL function address is used directly. An adapter is needed for a fixed extra argument or special buffer ownership.

On the MCU, there are no Method/WidgetMethod descriptors, individual `valid` entries, generic Arguments/WidgetArguments, string-based property overlap checks, or phase sorting. Range, enum, property-compatibility, and Grid-layout checks reside in the PC codecs. Phases become the element order of the wire map on the PC; the screen encoder disables CBOR key sorting. Arbitrary canonical re-encoding of a binary packet is invalid: it can alter execution order. Editing and conversion are performed through encodeScreen/decodeScreen.

The loader retains buffer-bounds, CBOR-shape, table-index, storage-limit, version/ABI, resource-presence, and component-registration checks. These are preconditions for reading, binding, and instantiation. There is no repeated semantic verification of a compiled program. Passing arbitrary CBOR while bypassing the compiler is not a supported authoring workflow.

Styles and standard widgets have separate signature spaces because their receivers (`lv_style_t` and `lv_obj_t`) differ. All standard widgets share one signature space and dense method arrays. When `LV_USE_*` is disabled, the reserved slot contains `nullptr` and is not advertised as an available factory; the current full configuration has no sparsity from legacy numbers.

## Extensions

Compositions of standard objects remain data and load without rebuilding. A NativeWidget is registered on a `WidgetRegistry` instance at runtime: ID, namespaced name, component ABI version, factory, executor, and catalog for the PC. The registry is passed explicitly to `ScreenRuntime` and `runtime_capabilities_json`. There is no global registry.

A component's native executor uses its own dense arrays per signature and the shared `invoke_widget`. A unique complex operation remains an ordinary C++ function; its executor reads arguments directly when needed. Dynamic registration binds already-available machine code; it does not load new executable code from CBOR.

Unregistering forbids new instances. Existing nodes retain an immutable description of their registration. Borrowed text and points belong to the instance until object deletion. Changing a component's method set requires a new component ABI; an old packet is rejected during binding.

The catalog containing names, constraints, and phases is separated from the call arrays. It is needed by the PC and capability publication; the executor does not parse it. An extension does not automatically receive a visual editor form: the contract and programmatic JSON/CBOR codec are available.

## Compatibility

v1 packets do not execute as v2. To migrate, the source JSON is recompiled with the new codec, and the browser and firmware are updated together. v2 numbers are fixed by their own lock files; new methods are appended to the end of their signature's array. Retired slots in future v2 versions must not be reused without an explicit new ABI decision.
