# Shared Services, Codecs, and Modular Editor Verification

[Русский](REVIEW_20261022-4_core_runtime-services.ru.md)
Date: 2026-10-22. Working folder: ../lvgl-cbor.

Implemented capabilities of connected firmware, shared StyleService, validating bidirectional codecs, shared document validation, and splitting of App.vue. Details and boundaries: [guide](../readme_runtime_services.md), [ADR](../adr/ADR_20261022_core_capabilities-style-service.md).

## Checks Performed

| Check | Result |
|---|---|
| npm test | 203 tests, 203 passed, no skips |
| npm run contract:check | Derived JS/C++ and index table match contracts; verification without overwriting |
| tools/test_native.ps1 | Three rebuilt EXEs with real LVGL 9.6/TinyCBOR passed |
| JSON → CBOR → JSON | All seven examples preserve operations on re-encoding; title and Button.text are restored |
| CLI encode_screen/decode_screen | Shared example processed in both directions, results in ignored local |
| Native capability snapshot | JSON parsed: 12 available factories, 138 style operations, actual registered resources, testbed limits 3584 bytes |
| npm run build and pack_assets | Website built and packed into testbed image |
| tools/build_s3.ps1 | Final firmware build succeeded |
| Browser, ?sim=1 | HTTP/WS online, both pages, style and screen checks, preview; no console warnings/errors in final session |

Native services tests static/dynamic separation, shared global style in both executors, stable address on replacement, editing a named region of an active screen, release on unload and external DELETE, ownership of a reparented node, explicit cache, protection of a retained region from cleanup, and snapshot of Grid arrays after source replacement.

JS tests cancellation of previous session on address change, ignoring stale HTTP response, refreshing capabilities on boot ID change, INFO visibility for old firmware while blocking commands without capabilities, foreign/invalid ACKs, and paired value converters.

Browser screenshot: `../../local/modular-editor-verified.png`. Verified URL `http://127.0.0.1:5298/?sim=1` is available in emulation mode.

## Compatibility and Verification Limitations

Assigned method/signature IDs were not renumbered; ABI lock files preserved. Fingerprints updated:

- style: d44036197da945ae16c50d489188df3e4a569230fb96b8881b45e4e12cf9e2cd
- screen: c5ce631fe5aa068e6a6b14422eea4cbcaebc294571796220c5017c5e81680c22

In the S3 build, LVGL warnings remain for two previous generic flag operations pinned in the screen ABI. There are no build errors.

The physical board was not flashed, the new HTTP endpoint was not tested on it, and LCD operation of this version is not claimed. The browser emulator does not execute LVGL. Memory profiling, automatic reaction to low memory, OOM injection, and automatic tree recovery from cache were not performed.
