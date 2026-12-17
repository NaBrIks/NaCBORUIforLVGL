# Numeric Style Instructions and Dedicated Contract

[Русский](ADR_20261021_contracts_style-opcode-contract.ru.md)
Status: accepted for the first experiment on 2026-10-21 at the owner's direct request.

Extends ADR_20261020_core_runtime-symbolic-names.md: its prohibition of a numeric dictionary does not apply to the now-permitted indexing of style methods. Names of application fields, sources, bindings, styles, and resources remain symbolic.

Uses contracts/style-api-v1.json as the single fixed index of LVGL 9.4.0 shared methods and signatures. Each family has separate numbering. In the current experiment, the low byte is the sequential shared method index, and the high byte is the expected signature. There is one descriptor table per family; calls are dispatched through proper typed wrappers.

JSON↔CBOR conversions reside in packages/style-codec and do not depend on Vue. C++ descriptors and the JS contract are generated from the same JSON. HTML sorting does not renumber the wire contract.

Two named-style scopes: global and screen. Replacement is full, with a stable slot address. Composition: copy → merge in the specified order → own properties. There is no live dependency on copied sources.

A comparison of separate signature tables and the variant without a high byte is preserved in readme_style_protocol.md. Measuring the gain and deciding the final format of future versions remain open.
