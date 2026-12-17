# Mandatory UI Principles

[Русский](readme_ui_principles.ru.md)

This document contains the owner's complete shared UI standard. It is mandatory for the template and projects built from it; specific implementation and acceptance requirements reside in the kit's `REQUIREMENTS.md` or the corresponding document of the target project.

## Owner's Mandatory UI Standard (2026-10-19)

Apply when creating and modifying UIs across all projects without repeated reminders. These are requirements on the outcome; deviations are allowed only by explicit new instruction from the owner. General advice about "modern pretty design" is not grounds for deviation.

The primary goal is a dense, logical technical interface with minimal row height and fast vertical eye comparison across data.

### Coherence of the Working Overview

The unit of UI layout is a coherent user task. Related data needed to understand a single object, state, or process must be visible together.

- Combine a modest amount of related data on one compact page. Do not create a separate page or tab for every metric, chart, table, or technical component.
- Place data that the user correlates or compares side by side and display them simultaneously.
- Use available space effectively: several small charts and tables can form a single overview without sacrificing readability.
- Place shared titles, object metadata, filters, period selectors, and actions once for the entire overview. Do not repeat identical blocks across multiple sections without a concrete workflow need.
- Split out a separate page only for an independent user task or a substantial volume of details. The mere existence of a separate chart or data source does not justify a separate page.
- Open expanded details and zoomed views of individual blocks on demand while preserving a useful overall overview.

Verification criterion: if understanding one situation requires switching between multiple pages even though the needed data fits in a single readable overview, the layout must be unified.

### Tabular Structure and Fixed Positions

- Show like objects as rows of a shared table: one object — one line of text by default, one parameter — the same column across all rows. Headers match values.
- Do not break vertical comparison with cards, explanations, decorative blocks, expanded details, or empty gaps between rows. Open details separately.
- Place independently compared parameters in separate columns or strictly aligned positions inside a cell. Adjacent text length, missing values, status, and data updates must not shift fields.
- On narrow screens, preserve comparison via horizontal scrolling or controlled column visibility. Do not automatically collapse a table into multi-line cards.

### Numbers, Time, Codecs, and Resolutions

- Right-align numbers by digit place and align decimals by the decimal separator. Use tabular figures of equal width, and monospace fonts where needed for technical fields.
- Use uniform units, consistent precision, and consistent format within a column; move the unit into the column header where possible. Do not switch units independently per row if that hinders comparison.
- Align hours under hours, minutes under minutes, seconds under seconds, and fractional seconds under fractional seconds. Use a shared format such as `HH:mm:ss` and consistent precision.
- Format dates uniformly: a dedicated column if needed for comparison; a tooltip if secondary metadata. Do not automatically add the date as a second line.
- `H.264`, `H.265`, and other codecs sit strictly aligned below one another in their column or fixed position.
- In resolutions, align width `X` and height `Y` separately as numbers; the `×` sign sits on one vertical line. Concatenating `"codec · X × Y"` without alignment is not sufficient.
- Mark missing values consistently while preserving column space. Updating numbers must not change column widths or row heights.

### Minimum Row Height

- Keep row height to the minimum needed for legible text and essential actions. Minimize vertical `padding`, `margin`, `line-height`, and gaps.
- Buttons, inputs, icons, and statuses must not unnecessarily inflate row height. Do not enlarge counters to heading size.
- Do not automatically place a subtitle under a title, an address under a name, a date under a counter, an explanation under a status, or other extra lines.
- Long text must not wrap arbitrarily and stretch the row. Achieve density through layout and spacing while keeping the font legible.

### Color, Statuses, Labels, and Details

- When coloring the existing name or value is sufficient, use that. Do not add a separate status, large badge, pill, capsule, or border solely for the same state.
- Do not duplicate a state simultaneously with colored text, an icon, a badge, and a caption. If additional visible disambiguation is needed, use a short word or a small icon without increasing row height.
- Put exact state explanations and diagnostics in a tooltip. A colored name with a tooltip is acceptable; a mandatory visible badge duplicating the color is unnecessary.
- Parameters for comparison are always visible in the table. Move only secondary metadata, long addresses, and explanations into a tooltip, compact disclosure, or separate panel.
- Do not repeat `"Source:"` and other obvious prefixes on every row when the column header defines the meaning. Preserve access to full values and copying of addresses/identifiers.
- Keep actions compact and in consistent positions. Obvious actions may be shown as icons with clear tooltips.

### Shared Styles and Template Usage

- Define sizes, spacing, typography, and colors centrally via shared styles, tokens, and components.
- Do not add oversized counter cards, hero blocks, giant headings, blank whitespace, decorative gradients, shadows, or animations solely for styling.
- For new or reworked UI, start from `UI.TechnicalShell`: read `AGENTS.md`, `README.md`, `docs/readme_ui_principles.md`, and `REQUIREMENTS.md`. Adapt requirements and palettes for other platforms rather than mechanically porting Razor/CSS.
- When creating a project from the template, preserve the full standard in the project's own UI requirements, and instruct `AGENTS.md` to read and apply this file mandatorily. A small project may store the standard directly in its `AGENTS.md`. Project instructions must not weaken the standard with generic styling advice.

### Visual Acceptance

After changing a UI, inspect the actual appearance with short/long names, varying digit counts and decimals, missing values, statuses, codecs, and resolutions. Verify vertical alignment, minimal height, absence of extra lines and badges, legibility, and stability during data updates. Fix any discovered violations before handoff. A successful build does not confirm UI correctness; if visual verification is unavailable, state so explicitly.
