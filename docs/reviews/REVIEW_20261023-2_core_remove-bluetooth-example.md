# Separating the Application Bluetooth Example from UI

[Русский](REVIEW_20261023-2_core_remove-bluetooth-example.ru.md)

Date: 2026-10-23. Owner decision: application libraries contain their own examples; NaCBORUIforLVGL is responsible for UI.

## Removed from the Current Tree

- Scan adapter, reducer, and the dependency on the external Bluetooth library.
- Registration of scanner sources/actions and its start/processing calls in the S3 example.
- Scanner page definition, its navigation item, and automatic addition during project provisioning.
- Dedicated scanner build profiles and flags, radio defaults, hardware script, and scanner-specific tests.
- Active guide and Bluetooth feature announcements in README. Common contract examples use neutral application names.

Common DataRegistry, scalar/struct/array schemas, bindings, events, API/MCP, and nested pages are preserved. Two general project-saving tests were moved to tests/project-provisioning.test.mjs; they no longer depend on the third-party example. The hardware composition scenario verifies regular pages and lifecycle policies.

## Transfer of Legacy Sources

Before removal, a package of 11 source/license files with checksums was prepared. The library project chat confirmed receipt into `NaBTools/examples/lvgl_scanner`, byte-for-byte verification, and a passing reducer test. This is a preserved legacy example of the earlier UI experiment. It manages Bluedroid directly and is not claimed to be integrated with the new BtEngine.

The main working demo of NaBTools is `examples/research`, and its web sources are located in `web`. Transferring the legacy materials does not replace or modify that example.

Historical ADRs and hardware reports preserve descriptions of earlier verifications; the responsibility boundary is clarified in the new ADR_20261023-2_core_ui-domain-boundary.md. Legacy user JSON/CBOR files, browser drafts, and on-device projects are not automatically stripped or rewritten.

## Verification

- `npm test`: 298 PASS; two scanner-specific tests removed, two general provisioning tests preserved.
- MCP: 8 PASS.
- Contracts and editor production build: PASS.
- Search across src/include/packages/frontend/integrations/tools/examples/tests: no imports, paths, flags, or calls to the former scanner adapter or its library.
- S3: full build succeeded; in the final sdkconfig Bluetooth is disabled, compile_commands contains no sources from the former adapter/external library, and firmware.bin contains no scanner symbolic sources. The device was not flashed.
- The generated test project of the common shell contains dashboard/radar/trip/shell, without the scanner page.

Device firmware, the running C6 demo, NTP, and network settings were not changed. Snapshots of old projects and real local data are not published.
