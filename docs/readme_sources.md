# External Sources and Licenses

[Русский](readme_sources.ru.md)
**Current decision 2026-10-30:** copyright holder Oleg Kozhevnikov's own code is offered under MIT, including his earlier frontend/RGB adaptations from his own ESP32-yaidfws. Root and nested `LICENSE`/metadata files have been updated by direct decision of the owner. The GPL tables and entries below describe earlier states as of their dates. Licenses of third-party materials have not changed; the active [exception registry](../LICENSES.md) preserves Tabler, LilyGO, LVGL, fonts, and external dependency terms.

For the ported RGB reset/init fragments, the per-file CC0-1.0 Espressif 2022 notice from Waveshare is separately retained rather than the vendor's root Apache license: [pinned source, provenance chain, and full CC0](../THIRD_PARTY_NOTICES.md). `board.cpp` is marked `MIT AND CC0-1.0`; the remaining own parts are MIT.

Research sources and registry of actually used dependencies. The XML engine was not ported into our own runtime.

- [LVGL 9.4 XML: sources](https://github.com/lvgl/lvgl/tree/v9.4.0/src/others/xml).
- [LVGL 9.4: MIT](https://github.com/lvgl/lvgl/blob/v9.4.0/LICENCE.txt).
- [Embedded Expat in LVGL 9.4](https://github.com/lvgl/lvgl/tree/v9.4.0/src/libs/expat).
- [XML status change in LVGL 9.5](https://lvgl.io/blog/announcement-lv_xml-removal-from-v9-5).
- [TinyCBOR](https://github.com/intel/tinycbor) and [MIT license](https://github.com/intel/tinycbor/blob/main/LICENSE).
- [Component espressif/cbor](https://components.espressif.com/components/espressif/cbor).

Our own runtime implementation using TinyCBOR and LVGL does not require the Pro XML engine. When incorporating third-party code, the license of the specific selected version must be respected and required notices preserved. Converting formats does not waive the license of copied code.

For the current tree, see [MIT and exception registry](../LICENSES.md). Dated entries below preserve provenance and previous licensing history.

## First Implementation, 2026-10-21

| Part | Version / provenance | License and notice location |
|---|---|---|
| LVGL | 9.6.0, IDF managed component `lvgl/lvgl` | MIT, `managed_components/lvgl__lvgl/LICENCE.txt` |
| TinyCBOR | `espressif/cbor` 0.6.1~4, IDF managed component | MIT, component `LICENSE` and `tinycbor/LICENSE` |
| HTTP/WS server | Historical component name `ESP32-yaidfws`, now [NaWServer](https://github.com/KOE73/NaWServer) | As of that implementation GPL-3.0-only, `idf_component.yml` and source project `LICENSE` |
| Demo board and display | Adaptation of `examples/touch_lcd7/main/board.cpp`, `graphics.cpp` of the same project, current LVGL 9.6 integration | GPL-3.0-only, `examples/s3_style_lab/LICENSE` |
| Frontend shell | Adapted themes, appearance state/menu, `Icon`, tooltip, and CSS from `examples/touch_lcd7/frontend/src` | GPL-3.0-only, `frontend/LICENSE`; CSS reduced to the needed skeleton |
| Local Tabler icons | Ported together with the initial shell | Notice `frontend/src/design/icons/LICENSE.txt` |
| JS CBOR | `cborg` 6.1.3 (style/screen) and 4.5.8 (project), from npm lock | Apache-2.0, copyright 2020 Rod Vagg; matching package notices, `LICENSES/Apache-2.0.txt` |
| UI and build | Vue 3.5.22, Vite 7.1.12, `@vitejs/plugin-vue` 6.0.1 | Respective npm package notices; exact dependencies in `package-lock.json` |

As of the first implementation date, GPL applied to the server and the then-current versions of adapted files. Later the copyright holder provided his own code under MIT while preserving third-party notices.

## Application Library Boundary, 2026-10-23

The previously tested Bluetooth example was removed from the UI project by owner decision. Its sources, tests, and guide are moved to the corresponding library project. There is no Bluetooth code or scanner library dependency in the current tree. Historical reports describe the former experiment rather than current functionality.

Touch uses `espressif/esp_lcd_touch` 1.2.1 and `espressif/esp_lcd_touch_gt911` 1.1.3 (Apache-2.0; notices in managed components). Wiring and pinout were adapted from the same GPL example `ESP32-yaidfws/examples/touch_lcd7`; driver sources themselves were not copied.

## API Catalog, 2026-10-22

`widget_api_lvgl_9_6.html` and `.data.json` were generated from public headers and operation tables of local LVGL 9.6.0. Names, signatures, and English descriptions originate from LVGL (MIT); [LVGL sources and notice](https://github.com/lvgl/lvgl/blob/v9.6.0/LICENCE.txt). Exact files and SHA256 hashes are listed in the catalog data. The Russian classification of sets and the generator were written in this project.

## Server Migration, 2026-10-23

The dependency was renamed from `ESP32-yaidfws` to `NaWServer`. Adapters live in `integrations/nawserver`. The earlier server revision was GPL-3.0-only. Terms of the selected external server revision are governed by its `LICENSE`.

## UI Dependency Update, 2026-10-23

Current versions: Vue 3.5.44 and Vite 7.3.7; `@vitejs/plugin-vue` 6.0.1 kept. Related `@vue/*` packages updated consistently. Noted npm audit entries fixed; [advisory, scope, and check results](reviews/REVIEW_20261023-3_web_vue-vite-security.md). Licenses and code provenance do not change.

## Independent T-Display-S3 Target, 2026-10-30

`examples/lilygo_t_display_s3` and `examples/common` are MIT. Pinout and ST7789 initialization parameters are adapted from official MIT materials [LilyGo-Display-IDF](https://github.com/Xinyuan-LilyGO/LilyGo-Display-IDF/blob/master/main/display_s3.c) and [T-Display-S3](https://github.com/Xinyuan-LilyGO/T-Display-S3/blob/main/examples/tft/pin_config.h). Copyright notice and MIT text are preserved in `examples/lilygo_t_display_s3/NOTICE`. The driver uses public `esp_lcd` from ESP-IDF 5.5.6 (Apache-2.0); the GPL adaptation of the large RGB board and editor shell are not included in this target.

LVGL 9.6.0 / `espressif-cbor` 0.6.1~4 are reused as source components; there are no new copies of the libraries in Git. Shared `Appearance` and `DemoData` were written in this project. For USB tests, external `pyserial` (BSD-3-Clause) is installed into the Python environment; its sources are not copied into the repository.

## Windows System Metrics (added 2026-10-30)

The example `examples/windows_player/src/system_metrics.cpp` is own MIT code using standard Windows SDK APIs `PDH`/`DXGI`/`GlobalMemoryStatusEx`. Third-party implementations, vendor SDKs, WMI, and new packages were not added; system DLLs and Segoe UI files are not copied into the repository. Primary API references and metric semantics are listed in the [report](reviews/REVIEW_20261030-3_examples_windows-system.md).

## Preparation for Move to NaBrIks, 2026-10-30

Own frontend/RGB adaptations are included in the copyright holder's MIT decision of 2026-10-30. Third-party notices and terms are preserved in the [exception registry](../LICENSES.md) and [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).
