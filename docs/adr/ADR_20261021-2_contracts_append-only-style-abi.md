# Immutable ABI Method and Signature Numbers

[Русский](ADR_20261021-2_contracts_append-only-style-abi.ru.md)
Owner decision from 2026-10-21. Extends the ADR on instruction indexing.

Within each family and ABI version, method and signature numbers are permanently fixed. New entries receive a number strictly higher than the highest previously assigned one. Reordering table rows, upgrading LVGL, and removing a function do not change existing numbers.

A removed method remains as a `retired: true` entry with its old name, types, index, and opcode. The executor rejects it as unavailable; calling another method under that code is prohibited. It is a reserved gap, not a free slot. When a signature changes, the old entry becomes retired, and the new one receives a new method index and, if necessary, a new signature. Signatures are likewise never deleted or renumbered.

The contract is `contracts/style-api-v1.json`, and the locked registry is `contracts/style-abi-v1.lock.json`. The generator validates the contract against the lock registry before emitting C++/JS. Updating via `node tools/style_contract.mjs --update` matches methods by name and types, preserves old entries, and appends new ones. After verifying the extension, the lock registry is updated with the current contract; old rows must not be modified. Checks: `tests/style-abi.test.mjs`.

Numeric references in stored CBOR style descriptions continue to denote the same operations. Editor references by symbolic names resolve only to active methods; retired entries are neither offered nor decoded into an executable description. On the MCU side, reserved slots are never called. Exhausting the method or signature byte will require a new ABI version rather than reusing numbers.

Names of data, sources, and bindings remain symbolic. If a binding stores a numeric reference to a style operation, it follows the same rule; an unavailable operation yields an error rather than silently modifying another property. This does not introduce numeric IDs for application data.

Number compatibility does not equal automatic capability negotiation. The testbench currently requires an exact SHA256 match between the browser and MCU contracts; extending the contract changes the SHA256 and requires updating both sides. More flexible capability negotiation is not yet implemented.

In the LVGL 9.4.0 → 9.6.0 transition, all 128 old methods and 26 signatures were preserved; methods 128–137 and signatures 26–27 were added. The one-time reset from scratch authorized by the owner was not needed.
