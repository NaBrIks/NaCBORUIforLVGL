# Windows: Window Resize and Adaptive Pages

[Русский](REVIEW_20261030-2_examples_windows-resize.ru.md)

Date: 2026-10-30. Owner task: charts and pages must use available space when the Windows window is resized.

## Changes

- LVGL Win32 backend enabled in normal desktop mode (`simulator_mode=false`): resize border and maximize are available. `WM_SIZE` and the framebuffer are handled by the original LVGL 9.6.0 backend without copying its implementation.
- The native menu is accounted for when calculating the client area. The initial area size actually equals the project size rather than being reduced by the menu height.
- `ScreenViewport::Display` is an explicit C++ host parameter. It allows opening a project in an already resized display. The default remains `Declared`; size mismatch on load in that mode is still rejected.
- Shell, Home, Data, Settings, and System use ordinary Grid/Flex commands, percentage sizes, and `FR` from the existing JSON/CBOR contract. Status bar 28 px, bottom menu 44 px; all remaining space sits between them.
- Large and small charts grow with the available area. Their history and object pointers do not depend on geometry changes. For more than 32 logical processors and two GPUs, a dedicated scroll area remains; when height is sufficient, its content also grows to occupy the available space.
- Settings preserves compact placement of regular controls; the input field, containers, and column widths grow. The circular arc mini-example keeps a 100×100 square so the native LVGL arc and its value do not diverge in a rectangular cell.

The normal demo has a minimum client area of 800×480. Small standalone projects can start with their own smaller minimum. Maximum window size is limited to 4096 px per side; initial file/document size validation remains unchanged. Fonts do not stretch, and layout is not guessed by ID. Automatic topology adaptation applies only to the built-in demo.

## Acceptance

- Release build — PASS. Real Win32 client resize verified via CBOR command `resize` → `SetWindowPos`, followed by standard `WM_SIZE`/backend/LVGL.
- Sequence 800×480 → 1200×800 → 1600×900 → 1024×768 → 800×480. At each size, all four pages and their components were verified.
- Page roots match the container between the status bar and menu exactly. Menu buttons span the entire bottom width without gaps; no visible component overflows its container. In the 32 CPU / 2 GPU configuration, no scrolling is required.
- The current instance is resized; the instance ID remains constant on resize. `demo.level=67` and `demo.text=Resize` are preserved across page and size passes; the system source sequence continues increasing.
- A CBOR project with declared size 800×480 loaded successfully into a 1200×800 display. Window size was not reset; invalid resize 200×100 was rejected without changing the page or geometry.
- Previous Windows checks of all 12 types, four schemes, popup, writeback, focus/EDITED, JSON/CBOR, and invalid loads — PASS.
- Real CPU/RAM/GPU, full 32-sample history, and off-page collection — PASS.
- Native suite — PASS, including a dedicated `Declared`/`Display` check: strict mode rejects a different size, adaptive mode loads, follows display changes without replacing the root, and allows reloading.
- Shared JS tests **310/310**, `contract:check` — PASS; wire ABI unchanged.
- Browser editor production build — PASS. SeMaps model updated via MCP and saved, `semaps check` without remarks; geometry unchanged.
- New Release EXE installed and launched; installed hash matches build. `WS_THICKFRAME` and `WS_MAXIMIZEBOX` confirmed on the real visible window; it did not seize foreground. Existing selected scheme preserved.

LVGL snapshots were inspected at different sizes. Acceptance additionally discovered insufficient height of the image/label row in Settings — fixed; components themselves were verified, not only the absence of scrollbars. Text node heights were additionally cross-checked against the line height of the actual font; increased the Settings title row, which lacked a few pixels. Data remains in history and is not regenerated for chart size.

Commands: `npm run player:build`, `npm run player:test`, `npm run player:test-system`, `npm run player:test-resize`, `powershell -NoProfile -File tools/test_native.ps1`, `npm test`. Snapshots and measurements — ignored `local/windows-resize`; local logs are not published. Checks were performed in hidden windows without OS input or activation. Boards, NTP, and network were not used. SeMaps geometry was not changed.

Native Settings snapshots: [800×480](../images/windows-responsive-800.png) and [1600×900](../images/windows-responsive-1600.png). Field values on them are verification data; these are LVGL snapshots, not desktop screenshots.

## System Overview Flex Grouping

A subsequent refinement from the owner was implemented with ordinary JSON/CBOR Flex commands. Four blocks with thin borders from the current scheme were produced: overall CPU and per-logical-processor, RAM, GPU load, GPU memory. CPU occupies the upper area; RAM/GPU/GPU memory divide the bottom row equally. Inside CPU, chart rows are also built with Flex. Charts fill the available area, while GPU memory rows keep a compact height. No new sources, C++ handlers, or methods were added.

Re-acceptance: 310 JS tests, Windows regression, real CPU/RAM/two GPUs with 32 samples and four schemes — PASS. Resize of all pages 800×480, 1200×800, 1600×900, 1024×768 and back — PASS. Additionally verified four separate block borders, equal width of bottom blocks, and absence of overlaps or overflows outside the parent. Inspected real LVGL snapshots on small and large windows.
