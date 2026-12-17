# Windows LVGL Player — Verification 2026-10-29

[Русский](REVIEW_20261029-2_examples_windows-player.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

## Result

Added an independent MIT example `examples/windows_player`: real LVGL 9.6.0
Win32 backend, existing C++ services, and shared JS codecs. JSON compiles to
CBOR on PC; C++ runtime, bindings, and events are not duplicated. No new ABI or JSON
parser in C++ was added. S3 was not queried, reset, or flashed;
its sources/project/FS were not modified. NTP settings were not touched.

## Verified

| Check | Result |
| --- | --- |
| MSVC x64 Release, real LVGL 9.6.0 / TinyCBOR | Build succeeded |
| Shared JavaScript tests | 303 PASS, including two new desktop loader tests |
| `npm run contract:check` | PASS; previous style v2 / screen v3 |
| `npm run build` | Editor build succeeded |
| `npm run player:test` | PASS; real Win32 windows and C++ runtime |
| SeMaps renderer / `semaps check` | `no problems found`; map saved, `unsaved=[]` |

The windowed integration test launches the launcher with a path containing spaces
and Cyrillic characters. Verified JSON/CBOR, numeric/formatted binding, publishing
CBOR values, writable source, registered actions, navigation, and
child page retention. On return, the latest source value is available.
Verified watcher (including saving broken JSON and subsequent fix),
rejection on corrupted CBOR/unknown root resource while preserving the previous screen,
standard placeholder for an errored child page, new resolution, and shutdown.
After same-size reload, application data and correct `CHECKED` state are preserved.

Visually inspected the real Windows 800×480 composition with DPI scaling:
status bar, speed arc, labels, switch, and bottom menu fit.
Tested via mouse: action `Add 1`, stopping the generator with the switch (value
did not change for several seconds), navigating to Details, action `Add 10`, and returning:
counter and last speed value were preserved. Ctrl+O opens the system
file picker; F5 reloads the file. The final additional visual check
after fixing the state constant was stopped by the owner with Esc;
state restoration after the fix is confirmed by the integration test.

During acceptance, two desktop example defects were fixed: hidden console startup
no longer hides the LVGL window; both edges of a short click are read by LVGL immediately
so down/up are not lost between driver ticks. The `CHECKED` value in the demo was fixed
to match the LVGL 9.6 contract (4); the test checks its match and application after reload.

## Boundaries

- File-based and local stdio operation; editor HTTP/WS server on PC is not yet implemented.
- JSON requires the Node launcher; a standalone Node runtime is not bundled.
- The Windows app registers its own sources, actions, and resources. S3 native
  widgets are not substituted automatically: a portable implementation must be registered.
- Clock uses Windows system time. Speed data is an explicitly labeled standalone demo.
- Changing resolution creates a new desktop session with fresh demo data;
  normal reload at the same size preserves the application registry.
- Builds, packages, and private logs reside only in ignored `local/` / OS temp.
  Original user documents are not overwritten.

[Guide](../readme_windows_player.md) ·
[Example and commands](../../examples/windows_player/README.md)
