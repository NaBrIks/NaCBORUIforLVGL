# Appearance Schemes: Idea Verification and Boundaries — 2026-10-29

[Русский](REVIEW_20261029_examples_appearance-schemes.ru.md)

Update 2026-10-30: the portable part of Appearance and DemoData was extracted into
`examples/common`, successfully built, and tested on T-Display-S3. The earlier board
identification question is resolved. See the [new hardware acceptance](REVIEW_20261030_examples_lilygo-t-display.md).
The analysis of the initial Windows stage is preserved below; its plans must not be presented
as incomplete status of the subsequent hardware work.

Verified the Windows example and shared runtime after adding the settings page.
Core, ABI, S3, and sibling projects were not changed. Hardware acceptance of a new board
is not included in the results below: its exact model must be established before flashing.

## Conclusion

For the current task, named appearance roles and the regular LVGL style stack are sufficient.
A scheme updates the values of shared resources, and pages explicitly attach
roles to component parts and states. A second renderer, CSS selectors,
global RGB replacement, or recreating the project when choosing a color is not required.

This aligns with standard LVGL mechanisms: style attachment order,
state precedence, theme extension, and consumer notification via
`lv_obj_report_style_change`. See [style order and states](https://lvgl.io/docs/open/9.4/details/common-widget-features/styles/overview)
and [modifying shared styles](https://lvgl.io/docs/open/9.4/details/common-widget-features/styles/style_sheets.html).
The referenced guide is for version 9.4; actual behavior was additionally verified
against sources and tested on target LVGL 9.6.0, not accepted solely from documentation.

JSON on the PC remains the input format for shared codecs. The native player
receives CBOR and uses the same ProjectService, ScreenRuntime, StyleService,
DataRegistry, and dispatchers. The Win32 window, file dialogs, and system font are
Windows adapters, not an alternative UI/binding implementation.

## Findings and Verified Behavior

| Issue | Result and Resolution |
| --- | --- |
| DEFAULT does not override a more specific theme state | Confirmed for an ON switch; fixed via explicit INDICATOR/CHECKED. OFF transparency preserved. |
| Keyboard focus differs from plain FOCUSED | An additional test reproduced an unintended button outline. Added FOCUS_KEY for buttons and FOCUS_KEY/EDITED for arcs. Verified combinations with CHECKED/DISABLED and styling of remaining interactive types. |
| Textarea manages its own focus | Restoring text may fire a focus event; LVGL normalizes EDITED per group state. The test checks the effective state and color without replacing LVGL handlers. |
| Popup is outside the authoring page tree | Standard dropdown creates a separate object. The application's theme extension attaches shared resources and font to it; verified opening, selection, and palette switching while the list is already open. |
| No scrolling, yet long values overflow the edge | Counter and scheme label have explicit dimensions and standard ellipsis, while speed inside the arc uses a fixed box. Verified `180.0 km/h`, a large counter, and 32 Cyrillic characters without changing bounds. |
| Inner field scrolling differs from page scrolling | The page fits between the statusbar and menu. Long entered text scrolls inside the bounded textarea; there is no promise to show any 32 characters entirely in two lines. |
| Style must outlive its consumers | Project is destroyed before Appearance, and theme before font. Shared StyleValue addresses remain constant; copying the theme owner is forbidden. Reloads and hidden process shutdown were verified. |
| Cached page gets the stale palette | Attached roles stay shared by address. Verified cache/retain, returning to the page, data, and instance IDs after selecting a scheme. |
| Invalid document breaks the live screen | Verified malformed JSON/CBOR, missing resource, root failure, and isolated child page error. Existing previous-root/placeholder preservation mechanisms are used. |

For focus testing, ordinary common commands are used in a temporary project;
for actions, internal LVGL events are used. OS mouse/keyboard input is not sent; test
windows are hidden, and non-activation is verified programmatically.

## Boundaries That Must Not Be Hidden

- Roles are an explicit contract between the application and the project. An external page without
  `global-static:ui.*` references will not automatically become themed. A local property
  overrides an attached role; `copy/merge` create a snapshot rather than a live link.
  A native component with its own color constants must explicitly support roles.
- `global-static` denotes an external application resource. It is not a promise of
  immutability of its contents: the owner updates `StyleValue` at the same address,
  and the consumer holds a borrowed `const lv_style_t *`.
- Tested the 12 types of our contract and the listed states. This is not the entire
  LVGL catalog and not every possible combination. New widgets, scrollbars, placeholders,
  and additional parts require their own verification. For example, a separate
  `TEXTAREA_PLACEHOLDER` part is not yet represented in our contract; ABI was not extended just for the example.
- Currently one binding per method per node is allowed. Two `state` rules with
  different masks are also rejected: an additional test confirmed this.
  Arbitrary independent CHECKED/DISABLED bindings via the same method cannot be promised.
  If needed, first clarify target identity for a persistent mask
  and align PC/native validation; do not introduce a workaround in the editor alone.
- Catalog preparation precedes application. Selection runs in a single
  serialized UI context, so no frame is drawn mid-way through a role swap.
  This is not a transaction with guaranteed rollback under out-of-memory:
  `lv_style_copy` resets and refills the style. No OOM guarantees are claimed.
- All variants are pre-built: currently 4 × 15 roles plus 15 active
  values. On Windows this is a tested simple path; RAM, fragmentation, and update
  time on a specific MCU have not yet been measured. An automatic memory policy
  and update optimizer were not added; switching schemes is a rare action.
- The schemes menu in the Windows catalog is currently conveyed via metadata of small
  technical screen records in a regular project-envelope. This is a local
  example convention, not a new public project theme format.
- Segoe UI is loaded from the Windows installation and is not redistributed. One cannot
  simply drop this system file into firmware. For Cyrillic on another
  platform, an appropriately licensed font resource is needed.

## Minimal Further Development

Color and shape should be specified separately. For sharp/rounded styling,
a small set of geometric roles suffices: radius, padding, gap,
border width. Local values for these properties should be kept only where
they are intentionally fixed. Shape switching should be tested separately: unlike
color, it can trigger re-layout and overflow.

Flex/Grid and page structure remain part of the project. Engine portability
does not turn an 800×480 layout into a readable layout for a small display. A different
area requires a suitable project/layout and its own size; it is unacceptable
to claim a scaled-down picture as proof of interface usability.

When porting schemes to an MCU, first extract the portable part of Appearance without
filesystem/Win32/system fonts and reuse it across the two examples.
Do not duplicate a second role handler and do not add a theme into ScreenRuntime.
A shared public theme section should be formalized after such hardware verification,
once real requirements are known, rather than extending the ABI prematurely.

Sources continue to belong to the application: pausing bindings of a hidden page
does not stop data collection. The latest value is provided by DataRegistry, and chart
history is provided by a bounded source buffer. The current speed generator uses
absolute time phase; `demo.running=false` stops speed publications,
and upon re-enabling it jumps back to the current phase. This is a specific semantic of
the demo source, not a property of binding pause or scheme selection.

## Verification Summary

- MSVC Release Windows/LVGL 9.6.0: build succeeded.
- Hidden Win32: 12 types, four schemes, ON/OFF, combined focus,
  editing, writeback, popup, long values, cache/retain,
  reload, error documents, resolution change, and shutdown — PASS.
- `tools/test_native.ps1`: all C++/LVGL/TinyCBOR groups — PASS, including
  styles, data/bindings, native extensions, storage, and page composition.
- `npm run build`: web editor built; hardware operation of the web stack is not proven by this.

JS test count and Windows application setup outcome are reported in the
[settings page report](REVIEW_20261029-4_examples_windows-settings.md).
Local USB identifiers, camera shots, and testbed details remain ignored.
