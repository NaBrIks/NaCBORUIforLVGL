# 2026-11-09 — Numeric Layout Diagnostics

[Русский](REVIEW_20261109_core_layout-debug.ru.md)
> MCP results in this report refer to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


Only standard LVGL styles are implemented: a 1 px inset outline and 8×8 A8 tiles with custom 5×6 digits. No overlay and no draw callback. Ten masks occupy 640 bytes of pixels; descriptors and style memory are counted separately. The mode is enabled by a flag, inherited by nested pages, and not written to the project.

Verified:

- Windows target built with real LVGL 9.6 and NaWServer.
- Native composition/screen/project tests passed. Added comparisons of coordinates, content sizes, scroll offsets, style property restoration, cache, new nested pages, and flag persistence across refresh.
- End-to-end `test-layout-debug.mjs`: real MCP discovers `ui.layout_debug`, executes the action through the existing API, and receives a real frame. On the test frame, 91,182 magenta pixels were detected; when turned off, the BMP matches the original byte-for-byte. Geometry and project revision do not change. The mode persists after refresh.
- Frame visually inspected: depth digits are distinguishable on light and dark backgrounds; the nested page root continues the tree numbering.
- Running Windows player updated. The previously selected nested page was restored via a standard MCP navigation event, the window size was restored, and the saved project revision remained unchanged. Diagnostics were left turned off.
- Checked Uncrustify 0.83.0_f for the affected C/C++ files and `git diff --check`.
- SeMaps `e_runtime` was updated via MCP, model saved; `semaps check` passed with no remarks.

The build had pre-existing warnings from the shared `sample_image.hpp` about `size_t` conversion and from MSBuild about the shared intermediate directory for native tests. There are no new build errors; those unrelated areas were not modified.

Physical boards and a monochrome/RGB565 display were neither tested nor flashed. Mouse/keyboard were not used. The end-to-end test used a separate temporary store. Captures, raw measurements, and current environment data exist only in ignored `local/windows-layout-debug/`.

Limitations of standard LVGL style priorities, object overlap, background images, and objects created late by application code are described in the [guide](../readme_layout_debug.md).

## Checkbox in MAUI Preview

Added per the owner's clarification in the preview header, next to expand and refresh. Verified in real Windows WebView2 and Android emulator WebView: MCP discovery → SPLA `invoke_action` → execution confirmation → new frame. Enabling in Windows and disabling in Android succeeded; refresh reads the state set by another client. `preview-stage` dimensions and coordinates in Windows matched before and after; the Android checkbox is visible and the header fits within a 412 CSS px width.

Windows and Android x64 builds: 0 errors/warnings. Core regression: 40 SPLA/MCP/queue/Stop/token-accounting/Markdown checks passed. No real LLM request was needed or executed for this checkbox. Screenshots are in ignored `local/maui_designer/`. MAUI Windows was restarted after explicit owner permission to reset RAM history; a single instance remained. Provider data remained in `SecureStorage`.

## Frame Copy and Readability Note

A standalone copy icon was added in the MAUI preview header. Windows: click in real WebView → system clipboard contains a bitmap whose dimensions matched the displayed PNG. Android emulator: click succeeded without error, `ClipData` with a PNG URI was created via standard MAUI `FileProvider`, the cache file exists; the header with the extra icon fits within 412 CSS px. Windows and Android x64 builds passed with no warnings/errors. External pasting on physical Android was not tested.

The owner discovered that transparent fill is unusable on a real complex screen. This limits early acceptance on a simple test frame: digit visibility in a simple example did not prove readability on an arbitrary composition. Transparent regions of masks pass all ancestor patterns through, creating dense overlap; downscaling the frame further degrades the 5×6 character cell. Per the owner's direct instruction, diagnostic styles were left unchanged. Proposal, NOT yet implemented: outline-only for viewing the original design; a separate tree-inspection mode with an opaque background, high-contrast technical palette, and larger/sparser digits. Background `bg_opa`/`bg_color` is standard and does not alter layout.

The final Android ARM64 APK was also built with no warnings/errors; ARM64 and x64 install copies were updated in ignored `local/maui_designer/release`. A physical phone is not considered verified by this.

## 16×16 A1 and Independent Parameters

Following the owner's clarification, transparent 16×16 A1 tiles, 10×12 digits, separate outlines/digits, opacity, and individual depths were implemented. The old A8/8×8 description above refers to the previous iteration. The size of the new masks is exactly 320 bytes (`static_assert`), descriptors/styles/LVGL runtime separate; the internal decoder was not modified or profiled.

Native composition/screen/project tests passed. End-to-end MCP/NaWServer testing confirmed real A1 rendering, independent modes, selected depth, `opacity=0`, empty set, refresh, and exact BMP restoration without changing revision. Windows and Android x64 built with no warnings/errors; native Windows retained the previous `sample_image.hpp` warning. In the live Windows UI, `outlines=true`, `digits=true`, `opacity=128`, `allDepths=false`, `depths=[2]` were selected; reading via MCP confirmed the same parameters. In Android, the panel was opened, read the state from Windows, and was visually inspected. There is no `preview-stage` geometry shift. Canvas and project revision were preserved on update.

No new source was added: the former `ui.layout_debug` became an object, the bool action was preserved; action `ui.layout_debug_options` uses the standard registry schema. The 32-source limit was not raised. Public API/codecs did not gain a separate network stack. Captures and environment data are only in ignored `local/`. MCUs were not flashed.

The final Android ARM64 build also finished with no warnings/errors; installable ARM64/x64 APKs and the SHA256 manifest were updated in ignored `local/maui_designer/release`. Android writeback was verified: depth 3 was enabled and disabled, the resulting set `[2]` was confirmed by MCP; the panel fits completely in the viewport.

## Two Permanent Rows, Independent Colors, and Width

Per the owner's correction, menus and global checkboxes were removed. Two aligned rows of level/color squares are now permanently visible: outlines and digits. Colors are independent across types and depths, defaulting to ROYGBIV (7-color rainbow palette). Width is configurable 1–16 px, defaulting to 3 px. Masks remained A1/320 bytes, with lazy styles only on active depths.

Native tests confirmed distinct `outline`/`bg_image_recolor` colors, 3/5 px widths, unchanged geometry, and cache/mount/refresh/teardown. Real MCP/NaWServer testing verified independent colors and width, exact BMP restoration, and project revision. In the Windows UI, distinct sets were configured: `outlines [4,5]`, `digits [5,6]`, green outline and red digits for level 5, width 5; MCP confirmed the values. `preview-stage` coordinates/size matched before and after. Then the original level 5, palette, and 3 px were restored. The `"Remote"` (`"Пульт"`) page and saved project revision were restored after the update. Windows/Android x64 builds passed with no warnings/errors; the interfaces were visually inspected.

A separate read-only repro on a hidden target confirmed the outermost tile overflowing a 37×29 label: 126 pixels inside, 76 outside bounds. Cause: LVGL 9.6 A8 fast path ignoring `clipped_img_area`. Vendor LVGL and `polygon_button` were not modified. The absence of digits on shaped buttons was explained: their shared native renderer draws its own vector path and supports `outline`, not `bg_image`.

Raw captures/parameters are in ignored `local/`. MCU and physical Android were untouched.

After a confirmed command, the client now preserves the confirmed parameters and refreshes only the frame. Previously, a subsequent `read snapshot` could overwrite them; this redundant read path was removed. Connecting and explicit refresh still read the current settings. Windows/Android x64/ARM64 builds of the fixed version completed with no warnings/errors. Current user parameters on the LVGL target were not reset during the latest MAUI update. The project, vendor LVGL, and `polygon_button` were not changed.

Regarding the owner's next question, actual Grid/Flex inspection and G/F remain analysis only: see `PLAN_20261109_layout-inspection.md`. Grid drawing is not implemented.

## Number / Type and Standard Designer

Per the owner's clarification, a permanently visible `"Number / type"` row with an independent checkbox per depth was added. It selects either a large digit or a large `G`/`F`, without combining two small characters. Outlines, label toggles, RGB, and opacity remain independent. Without Grid/Flex in type mode, no letter is shown.

Runtime reads effective `lv_obj_get_style_layout` only when applying enabled diagnostics. Lazy styles are shared by depth/actual layout type. Two masks added 64 bytes: twelve A1 masks total = 384 bytes of data. There are no new objects, overlay, draw callback, or forced layout update.

The application was moved entirely to `tools/designer`: App, SPLA Core, tests, SDK pin, build/install scripts, and guides. Fixed embedded-resource paths for shared prompts, guide links, and SeMaps via MCP. `ApplicationId` and `SecureStorage` remained unchanged; the old source directory in `examples` was removed. Temporary builds and APKs are in ignored `local/designer`; `bin`/`obj` and signing material are gitignored.

Checks:
- Native composition: Grid/Flex/none at the same depth; different masks, correct large glyph, original layout preserved; earlier geometry/cache/refresh checks passed.
- Isolated Windows NaWServer + MCP: passing `layoutType`, type instead of number, unchanged geometry/revision, refresh, and exact restoration of original pixels.
- SPLA Core: full existing suite of 40 assertions passed from the new path.
- Final Windows, Android x64, and ARM64 builds without warnings/errors. Windows launched; x64 installed in the emulator. The toggle was verified in both clients, including confirmed value from MCP and switching back to number. A physical phone is not verified by this check.
- Visual check: three rows align by checkbox X; fixed slots for digit/G/F, horizontal scroll when needed. On a narrow screen, the minimum height of the preview area was increased after adding the third row.
- The current project was not saved/modified; after the native update, the selected page and user parameters were restored. MCU was untouched.

An actual grid-line overlay and a separate read-only inspector were not added; they remain in the diagnostics plan. Verification artifacts and installable APKs are stored locally only.

## Final Simplification: One Global Checkbox

A subsequent owner instruction replaces the per-depth mode selection with one `"Type instead of number"` checkbox next to the global width/opacity settings. The separate third row was removed. Per-level controls kept only `"Outlines"` and `"Labels"` with their RGB colors. The mode was moved from `LayoutDebugLevel` into `LayoutDebugOptions` and into the root of `ui.layout_debug` / `ui.layout_debug_options` as `layoutType`. It applies to newly loaded pages as well. Reading the actual layout and shared masks did not change. Native composition and the isolated Windows NaWServer/MCP test pass with the new global argument, preserving geometry, project revision, and pixel restoration.

Final Windows/Android x64/ARM64 builds completed with no warnings or errors. In Windows and the emulator, exactly two level rows and one global toggle were confirmed. From Windows, disabling/enabling via SPLA/MCP with `layoutType` confirmed by the source was executed; level flags were preserved. The Windows app was updated and launched, APKs and SHA256 were updated locally. Documentation and SeMaps were aligned to the global mode; map checks and `diff --check` passed.

## Table, Splitter, and Localization

Diagnostics were rebuilt into a table: numbers in `thead` once; rows strictly in order: outline checkbox, outline color, background color, background checkbox. Global option labels: `G/F`, `px`, `α`. In the actual Windows panel, nine levels fit without overflow; cell centers of all four rows aligned. The background remains a diagnostic mask.

A persistent pointer/keyboard splitter was added. Per the owner's subsequent instruction, its grip consists of two short centered 28px vertical bars, without a long line. CSS tracks and `aria-valuenow` use invariant numbers. Dragging was tested with synthetic events inside the WebView without moving the physical mouse; the new ratio was saved and read back after restart. The current owner also changed the proportion; their last choice was not reset to the initial value.

123 pairs of standard EN/RU `.resx` resources. Switching without reconnect preserves the frame, draft, and diagnostic levels; both languages were actually tested. Language persists across restart. User/model history is not translated; external errors are preserved verbatim. The LLM kept English system instructions.

399 JS tests passed, `contract:check` and frontend production build passed; 40 SPLA Core assertions passed. Windows and Android x64/ARM64 were built. Key files were not read/modified; only the storage location and mechanism were confirmed.
