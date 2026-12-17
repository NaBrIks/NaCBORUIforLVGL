# First Style Implementation Checks

[Русский](REVIEW_20261021_core_style-lab-checks.ru.md)
Date: 2026-10-21. Directory: `../lvgl-cbor`. Physical board was not flashed. This is a check of a specific prototype, not a resource comparison between XML and CBOR.

## Confirmed

| Check | Result |
|---|---|
| `npm test` | 135 tests, 0 failures: roundtrip of all 128 methods, types, ranges, masks, setter overlaps, CBOR duplicates/truncation |
| Native MSVC Release, x64 | Built executor with real LVGL 9.4.0 and TinyCBOR from managed_components |
| Native integration run | Applied x, size, RGB, named font; copy→merge, full replace, uint32 max; changing source does not change snapshot |
| Rejection without replacing current style | Verified truncated CBOR, invalid signature, overlapping properties, out-of-range, missing source, and missing resource |
| HTML matrix | Column `"Парам."` (Params) between Sig # and C-signature is present for all 71 groups; signature nowrap preserved; source HTML structure check |
| Web production | Vite 7.1.12: build succeeded, assets packed into gzip for firmware |
| Browser 1280×720 | INFO and editor; JSON↔CBOR; invalid int argument; Cream/Nano and Dark/Nano; fixed shell and persistent task table |
| Actual dev editor URL | `http://127.0.0.1:5298/` |
| ESP32-S3 | PlatformIO espressif32 6.10.0, ESP-IDF 5.4.0, LVGL 9.4.0, espressif/cbor 0.6.1~4: firmware built |
| Static sizes of full firmware | PlatformIO: RAM 138,656 bytes, Flash 882,120 bytes; firmware.bin file 882,528 bytes. This is the entire demo with Wi-Fi/HTTP/WS/LVGL and assets, not the size of the executor alone |

Contract: SHA256 `2f573a0410e7058c18ccf7452dcfcb063fb98ecfdf76571c4d7fafe3450a0dd5`. 128 shared methods, 26 signatures. The count in HTML includes the style/obj receiver and selector; the count in the wire arguments table does not include the receiver.

Local logs: `local/js-tests.log`, `local/native-configure.log`, `local/native-build.log`, `local/web-build.log`, `local/firmware-final.log`. They are reproducible and ignored. Reproduction commands are in the example README.

## Evidence Limitations

Display bring-up, RGB synchronization, PSRAM, Wi-Fi, binary WS, actual task/heap metrics, and visible LCD changes were not verified on the board. When no board is connected, the web UI shows dashes/blanks; task rows and numeric metrics were not substituted with fake values. Different lengths and values of real task rows require hardware verification. HTTP↔WS integration was verified by build, not live exchange with the device.

Peak heap, runtime Flash/RAM of the core alone, decoding speed, and difference from XML were not measured. Static sizes of the full firmware cannot be considered the cost of TinyCBOR or the executor. Two RGB565 framebuffers of 800×480 require dynamic PSRAM memory; they are not included in PlatformIO's static RAM estimate.

Methods with pointers were verified in the example using a font resource. All 128 methods have a JS roundtrip and C++ wrapper, but not every one of them has a suitable resource and visible effect on a single label. Screen trees, events/bindings, arbitrary selectors, multiple attached styles, and removal of individual entries are not implemented yet.

![Editor without a connected board](style-lab-preview.png)
