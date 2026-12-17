# Proposal: Readable Tree Diagnostics

[Русский](IDEA_20261109_core_layout-debug-readability.ru.md)
Status: analysis, do not modify code before owner decision.

Transparent tiles across all levels simultaneously do not provide readable depth when components
are transparent. Changing color/opacity alone will not eliminate overlap. In a scaled-down
MCP preview, a 5×6 character cell also loses readability.

Minimal fix using standard styles: for tree inspection mode, set an opaque
neutral background on each component (`bg_opa=255`), a consistent contrasting palette,
disable existing gradients, and enlarge/space out the digit pattern. Masks remain A8;
more complex images, overlays, or draw callbacks are not required. Normal rules
of overlap, style specificity, and native drawing still apply.

For viewing the real design with borders, an outline without digit fill is preferred.
An alternative preserving original transparency: digit fill only at a selected depth
and outline on the rest; this requires an extra depth selector, so it is not the first
option under a minimal-change requirement.

Verification should be done on a complex composition with transparent containers, multiple levels,
and frame downscaling, rather than only on a simple test with opaque panels.

Implemented owner clarification: 16×16 A1, independent modes, and individual
depths; an opaque backing was neither adopted nor added. Tile shift remains a
proposal without a guarantee against overlap. For current behavior, see the guide.
