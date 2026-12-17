# Windows Settings Page — 2026-10-29

[Русский](REVIEW_20261029-4_examples_windows-settings.ru.md)

A standard CBOR page `settings` was added to the Windows player demo project. It is inserted into the existing container between the status bar and the bottom buttons. The demo opens it first for owner verification. The shared runtime and ABI were not changed.

Four buttons select schemes via the registered `ui.select_scheme` action. The `ui.scheme` source contains the ID and name; ordinary bindings update CHECKED and the label. The native menu uses the same method. The example includes all 12 standard contract types: obj, label, button, bar, slider, arc, line, image, checkbox, switch, textarea, dropdown; values/actions are connected to the existing demo sources and are not implemented by a separate mechanism.

After owner verification, an omission in the previous acceptance check was discovered: the test verified the switch in its OFF state, but not in its ON state. A more specific default-theme style on INDICATOR/CHECKED left ON blue. An explicit reference to `ui.indicator` for CHECKED was added, preserving OFF transparency. Shared roles also cover checkbox, knob, text cursor/selection, line, and sample image. A standard dropdown creates a separate popup window; the application attaches the same shared styles and font to it through the standard LVGL theme extension.

Russian labels are rendered by LVGL TinyTTF via the installed Windows Segoe UI. Presence of a Cyrillic glyph without a placeholder is checked. Font files are not copied into the repository. In the desktop profile, default-theme color transitions are disabled; selected buttons and the bottom navigation use an explicit CHECKED style from the current palette.

Verification:

- MSVC Release: build succeeded; a separate staging directory preserves the working application until the new version is ready.
- 307 JS tests — PASS; `contract:check` — PASS, ABI unchanged.
- Hidden Win32 LVGL: all four page buttons change the current scheme, checked state, label, menu, and colors without recreating the instance.
- Verified the mini-example button, 42.5 km/h data, bar value 43, cache/retain, return navigation, and persistence of the selection across restart.
- Across all four schemes, verified switch and checkbox ON/OFF states, indicator/knob color, slider write 65→66, character input/deletion in textarea, cursor color, opening dropdown, and selection write 0→1. Actual registry source values are verified after events, not only visual appearance.
- An additional check reproduced the default-theme outline on buttons under FOCUS_KEY. Explicit references for buttons and arcs were added. Combinations of focus, editing, selection, and disabled states were verified via ordinary common commands of a temporary project, without OS input.
- A long counter, speed 180.0 km/h, and 32 Cyrillic characters were verified separately. Field bounds remain unchanged; the counter ellipsis explicitly indicates truncation while the full source value is preserved. Textarea scrolls long text inside its own area; the outer page does not scroll.
- Verified pressed button color, lines/images, and popup background, including changing the scheme on an already open list without recreating its page. The popup fits above the bottom menu. Separate ON and popup snapshots of real LVGL were exported; the cream ON and other palettes were inspected.
- Actual coordinates of all described components were verified relative to their parents. Page scrolling is disabled; images were inspected in full.
- The standard unmodified demo project separately starts directly on Settings with the correct first value of the `ui.scheme` source.
- Mouse/keyboard input is not sent; the test verifies the hidden window and absence of activation. S3 was neither queried nor flashed.
- The tested Release EXE was installed into the player's working directory; SHA256 of the staging and working files match. The application was restarted without window activation; the standard demo project loaded successfully with the cream scheme.
- The SeMaps Windows-node description was updated via MCP and saved, `unsaved=[]`; `semaps check` — no issues. Map geometry was not changed. A new `render_view` is unavailable without an open SeMaps editor; the desktop was not switched for this.
- Shared C++/LVGL/TinyCBOR checks `tools/test_native.ps1` and the web editor build passed. Limits and theoretical analysis: [appearance schemes](REVIEW_20261029_examples_appearance-schemes.md).

Snapshots of the cream and dark schemes with the switch turned on:

![Cream](../images/windows-settings-cream.png)

![Dark](../images/windows-settings-dark.png)
