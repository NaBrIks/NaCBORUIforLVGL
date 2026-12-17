# Resizable Display Viewport Without Recreating the UI

[Русский](ADR_20261030_core_display-viewport.ru.md)
Date: 2026-10-30. Status: accepted per the owner's instruction on the Windows demo.

## Rationale

A desktop window changes size independently of a page's design dimensions.
Recompiling or reloading the entire project on every `WM_SIZE` would reset
instances, focus, local control edits, and the page cache. Scaling the rendered
image does not redistribute usable space.

## Decision

- The host selects `ScreenViewport::Declared` or `ScreenViewport::Display` when
  creating `ScreenRuntime`/`ProjectService`. The default is `Declared`: the
  previous requirement that sizes match when loading a standalone screen is
  preserved.
- `Display` permits loading a description with a different design size and sets
  the root to the current dimensions of the LVGL display. The Windows
  application explicitly selects this mode.
- LVGL's standard Win32 backend handles `WM_SIZE`, the framebuffer, and input
  coordinates. It changes the resolution in the LVGL context. The host contains
  no second rendering handler or global engine sizing policy.
- Root screens follow standard LVGL display resizing; nested pages keep their
  existing `fill`/`declared` policy. Grid/Flex, percentages, and `FR`
  redistribute space without re-executing CBOR.
- `screen.size` remains the design/initial-launch size rather than a record of
  current window geometry. Wire ABI and documents do not change; new optional
  C++ arguments require a normal library rebuild.

## Boundaries

Fixed coordinates in a user project remain fixed: responsive layout is defined
by the author. The engine does not guess the meaning of objects or scale fonts.
Switching a file/project preserves the previous lifecycle; resizing an existing
window does not reload the project or sources. Windows window dimensions and
constraints belong to the application. Firmware targets continue to use
`Declared` unless their application explicitly selects another mode.

Verification: [Windows resize](../reviews/REVIEW_20261030-2_examples_windows-resize.md).
