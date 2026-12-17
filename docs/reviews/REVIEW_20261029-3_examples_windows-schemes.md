# Four Windows Color Schemes — 2026-10-29

[Русский](REVIEW_20261029-3_examples_windows-schemes.ru.md)

## Implementation

The initial player with documentation was recorded in commit `2dfe4bd`.
The next stage adds only Windows styling: Light, Cream,
Emerald, Dark based on TechnicalShell base tokens. Shared runtime, ABI,
hardware demo, and S3 adapters were not changed. The board was not queried.

JSON palettes are compiled by the shared codecs. The application uses the existing
`parse_project`, `StyleRuntime`, `StyleValue::replace`, and static `StyleService`
resources. Pages attach roles via regular `global-static:ui.*` references
and part/state selectors. There is no component recognition by demo ID in the engine
and no RGB replacement by value match. The project is not rewritten.

Palettes are stored as data; shell CSS/code was not copied. Button text color
is computed for contrast. The thumb of an OFF switch is not covered by an
opaque indicator: standard LVGL state transparency is preserved.

## Verification

- MSVC x64 Release / LVGL 9.6.0: build succeeded.
- JS: 306 tests, including compilation/round-trip of all palettes, source colors,
  contrast of primary texts/statusbar/normal and pressed buttons, and rejection on invalid data.
- Real LVGL in a hidden Win32 process: four schemes, actual background/text/arc
  colors, neutral switch off state, unchanged bounds and instance IDs.
- Switching preserves the tab, 42.5 km/h, and counter 12345. Verified cache/retain,
  returning to the page with updated colors, reload, invalid scheme, and bad file.
- Verified standard checkmarks of the real Win32 menu with exactly one selected item.
- Selection is saved to a separate temporary settings file and restored by a new
  hidden process without `--scheme`.
- The test checks `IsWindowVisible == false` and absence of foreground on its own
  window. Physical input is not sent. The previously running window was not stopped;
  the new build uses a separate ignored `local/windows-player`.
- Snapshots via `lv_snapshot_take` were exported without desktop interaction,
  inspected, and saved in documentation. The 800×480 geometry is identical across all schemes.

## Boundaries

This is a Windows prototype of color schemes. Density/shape profiles and a general
project theme format have not been added yet. The Windows system frame/menu are styled by the OS.
Theming an external page requires explicit role references; local properties
override them, and `copy/merge` remain snapshots. Custom native drawing with hardcoded
color constants does not change automatically. The test does not click menus with the mouse
or activate the application, since the owner continues working on the computer.

[Guide and four images](../readme_windows_player.md#color-schemes)
