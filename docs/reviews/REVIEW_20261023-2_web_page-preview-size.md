# Page Size in Browser Preview — 2026-10-23

[Русский](REVIEW_20261023-2_web_page-preview-size.ru.md)

Owner requirement: a page carries its design size, and the browser rebuilds the preview area when the page is selected. Used the existing `screen.size`; contract and firmware were not changed. Automatic binding to the size already existed. Refined W/H tooltips, added an explicit "Page Size" reset, and changed the initial container mode to "Document Size". Enabling the container takes the current page size rather than one left over from a previous preview.

Checks:

- `npm run build`: passed.
- `npm test`: 285 of 285 passed.
- Chrome, existing isolated editor `http://localhost:5298/`: manual container 800×300; reset to page size; changing the test draft size to 800×408 immediately updates preview; switching to the shell yields 800×480; returning to the page yields 800×408.
- Re-enabling the container starts with 800×408 and "Document Size" selected. Manual size 800×300 clips content without stretching it. Screenshot: ignored `local/page-size-browser.png`.
- The size change in the test browser draft was restored to the original 800×480, then the shell screen was selected. Nothing was saved or applied on the MCU. The owner's tab on `127.0.0.1` was not used.

Browser preview remains a CSS approximation, and native components are shown as placeholders. This is a browser geometry check, not a visual acceptance of the LCD. Live pickup of external MCU project changes into an already open editor was not added in this work.
