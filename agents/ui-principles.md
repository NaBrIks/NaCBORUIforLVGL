# NaCBORUIforLVGL UI & Contrast Standards

> **Authoritative (`STOP`):** Mandatory summary for agent edits to the web editor (`frontend/`), demo UI layouts (`examples/`), and theme palettes (`examples/common/appearance/`). Full owner UI standard: [`readme_ui_principles.md`](../docs/readme_ui_principles.md) ([RU](../docs/readme_ui_principles.ru.md)). Color & contrast rules: [`readme_color_contrast.md`](../docs/readme_color_contrast.md) ([RU](../docs/readme_color_contrast.ru.md)).

1. **Holistic working overview:** Group related information needed for one task on one compact screen. Do not split single indicators, charts, or technical tables into separate tabs/pages without a distinct user task. Keep common headers, filters, and primary actions once per overview.
2. **Dense, aligned tabular structure:**
   - Show homogeneous items as single-line table rows where each parameter stays in one aligned column across rows. Do not break vertical scanning with cards, nested explanations, or empty gaps.
   - Right-align numbers, align fractions on the decimal separator using `tabular-nums`, keep uniform units per column, and keep missing-value placeholders uniform without shifting column widths or row heights.
   - Keep row heights minimal; do not stack secondary subtitles, addresses, or dates under item titles automatically.
3. **Color roles, status cues, and contrast:**
   - Define colors by semantic role per theme/scheme (`Light`, `Cream`, `Emerald`, `Dark`, and custom `theme.<id>.<role>`), measuring every foreground/background pair (including pressed, selected, and focused states) against the actual target pixel format (such as RGB565).
   - Target **4.5:1** contrast for normal text and **3:1** for meaningful non-text cues.
   - Never rely on color alone for important states; pair color with a compact monochrome-distinguishable marker (stripe, outline icon, or short label) in a fixed position without duplicating badges unnecessarily. Put full diagnostics in tooltips or explicit detail views.
4. **Shared styles & zero decoration bloat:** Centralize sizes, spacing, typography, and colors in shared styles/tokens/components. Avoid decorative hero cards, gradients, shadows, or animations that waste space or push data off screen.
5. **Visual verification:** Verify actual rendered pixels on short/long labels, varying digit widths, missing values, states, and narrow/wide viewports; a passing build alone does not verify UI geometry or contrast.
