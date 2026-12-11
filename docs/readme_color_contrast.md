# Color schemes, status cues, and contrast

[Русская версия](readme_color_contrast.ru.md)

Use this guide when designing themes for NaCBORUIforLVGL screens. The application defines status semantics, colors, and marker shapes in its project. NaCBORUIforLVGL and LVGL apply styles, selectors, and bindings. Named styles and application-owned scheme catalogs can both provide semantic color roles. [Schemes and style stacks (Russian)](readme_appearance.ru.md)

## Choosing colors

- Define colors by purpose. Examples include row text and background, the pressed background, secondary text, and an attention accent. Set each role for each scheme and measure it against the surface where it appears. A mint accent and near-white text can have similar lightness on a dark surface. On a light surface, several dark status colors may be legible individually and still be hard to distinguish from each other. [Android Developers on color roles](https://developer.android.com/design/ui/mobile/guides/styles/color)
- Give important states a compact visible cue that remains distinguishable in monochrome, such as a short stripe, an outline icon, or a brief label. Reserve a fixed location inside the existing row. Updating a state should preserve title alignment and row height. [W3C 1.4.1, Use of Color](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html)
- Use **4.5:1** against the background as the benchmark for normal text and **3:1** against adjacent colors for meaningful non-text cues. Include pressed, selected, and focused backgrounds when they change the affected surface. These ratios measure foreground-to-background contrast. Check that states can also be told apart by shape or label. [W3C 1.4.3, Contrast (Minimum)](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) · [W3C 1.4.11, Non-text Contrast](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html)

## Checking the target display

1. Use the effective colors after applying state selectors, local style overrides, and color filters. Account for compositing over the underlying surface wherever opacity is involved.
2. Convert each effective pair to the target display format, such as RGB565. Calculate each color's relative luminance in linear sRGB. Contrast is `(Llighter + 0.05) / (Ldarker + 0.05)`. Record the worst text and status-cue ratios for each scheme. [W3C contrast formula](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html#dfn-contrast-ratio)
3. Inspect the frame at the normal text and icon sizes, including in grayscale. Check the physical display at its usual brightness, lighting, and viewing angle. The numerical check measures color contrast. Visual inspection accounts for cue size, antialiasing, and the display itself.
