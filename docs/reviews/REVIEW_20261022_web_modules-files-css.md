# Modular Editor, Files, CSS, MCP — 2026-10-22

[Русский](REVIEW_20261022_web_modules-files-css.ru.md)
> The MCP results in this report apply to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


## Result

Implemented standalone document-io and css-codec, pluggable Vue file and CSS modules, standalone PC MCP adapter, and s3-no-editor variant. Native ABI v3/v2 and component registration were unchanged. Full editor version was flashed to ESP32-S3 COMx, MAC 02:00:00:00:00:01. Partition table was read and verified, only application 0x10000 was written; esptool verified the hash. Partition table, bootloader, and NVS were not overwritten.

Editor is available locally at http://127.0.0.1:5298/ and from the board at http://192.0.2.1/. Code and MCP client config were not automatically connected to Codex; the server was tested as a standalone stdio process by a real MCP client.

Flashed firmware.bin: 1,465,792 bytes; SHA-256 78551562a0b64ac396e2ac2b6b2cacc7fd6c852cbfe59037e6b2828db85e87c0.

## Sizes

Identical toolchain, LVGL 9.6.0, and sdkconfig (no line differences across full sdkconfig). Full build and s3-no-editor use the same sources, differing by the LVGL_CBOR_EMBED_EDITOR flag.

| Metric, bytes | Full build | Without embedded site |
|---|---:|---:|
| Flash, PlatformIO report | 1,465,392 | 1,308,620 |
| Static RAM | 140,584 | 140,504 |
| Compressed web files | 155,901 | 0 |

Excluding the site saves 156,772 bytes of Flash and 80 bytes of static RAM. The Flash difference includes arrays, metadata, and HTTP handler. Per ELF, s3-no-editor has no asset_N and asset_handler symbols. This variant was built and verified via ELF, not flashed to a physical board.

8 embedded files take 444,026 bytes before compression. They are stored in Flash as gzip arrays; decompressed by the browser, not the S3. This is file size, not a measurement of browser JS heap. HTTP/WS have their own working buffers. Large dist/reference files are not included in firmware.

| Editor variant | Compressed files, bytes |
|---|---:|
| Both modules | 155,901 |
| Files module only | 148,304 |
| CSS only | 153,938 |
| Without both modules | 144,930 |

## Automated and Browser Checks

- 225 JS tests: previous regression plus JSON/CBOR roundtrip of all examples, corruption/truncation of packets at every offset, limits, invalid formats/UTF-8, CSS values/states/parts, cascade/important/specificity, atomic failures, reverse export, and 300 deterministic malformed strings.
- Three native executable tests with real LVGL 9.6/TinyCBOR and check of native registration → actual capabilities → PC compiler passed.
- contract:check passed: style v2 SHA efdbe8aee4e961473bf8d671142361b1feb5ee8c582801d005acf1cd739acef2, screen v3 SHA fad10d7e4c7c808a22b5ce06af537f4c0062d458e5dc1ad8d4dff15cd788f050.
- Five MCP tests: real stdio initialize/list/call; compile/decode/CSS; write and CSS tools completely absent when disabled; MCP_ENABLED=0 exits without initialization; verified foreign ACKs, invalid capabilities/ABI, WS close, timeout, busy clearing, and forbidding concurrent command.
- In browser on 5298: saving/loading JSON and CBOR for both screen and style; CSS from input and file, export/copy, blocking unsupported property, successful ACK after apply. Screenshot reviewed: actions are compact, overall overview preserved, CSS panel collapsed by default.
- In browser directly from S3: modules loaded from the board, JSON imported, CSS applied, real screen accepted. Corrupted CBOR produced an error, title/document were preserved; then valid JSON loaded again.

## Hardware Verification

Through official MCP client/stdio and real HTTP/WS of the board, 1 style write and 32 screen replacements passed: two file formats for six examples plus 20 iterations of CSS export/import → JSON/CBOR → apply. Same boot_id before/after, no reboots during the test. This is a correctness and reload check, not a speed or dynamic heap benchmark.

check_embedded_assets.mjs compared every embedded web file byte-for-byte with dist; all matched. USB camera shows real LCD with JSON / CBOR / CSS / MCP title and 75% gauge. Camera confirms layout/labels and object visibility; exact colorimetry and pixel comparison were not performed.

One HTTP request immediately after hardware reset exceeded the 5-second timeout. Once API appeared, repeated byte-for-byte check and full hardware run passed. In the final run, boot_id before/after: s3-5220e2db.

## Evidence

Ignored local artifacts:

- local/modules-tests-final.log, modules-native-tests.log, modules-mcp-tests-final.log, modules-contract-check.log.
- local/modules-s3-build.log, modules-no-editor-build.log, modules-optional-builds.json.
- examples/s3_style_lab/main/assets.manifest.generated.json — each file, raw/Flash sizes.
- local/s3-deployment.json, s3-flash.log, modules-partition-check.log.
- local/modules-hardware-smoke.json, modules-hardware-smoke.log, modules-device-assets.json.
- local/modules-lcd-verified.jpg — USB Video Device shot, 1280×720.

CSS semantics/limits, module names, and connection instructions: [guide](../readme_modules_files_css_mcp.md). Changes are not committed or pushed.
