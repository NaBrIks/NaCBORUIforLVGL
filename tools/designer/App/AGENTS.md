# App instructions

This project is the MAUI Blazor Hybrid client for Windows and Android. Before changing or assessing its UI, read and apply [docs/ui-principles.md](docs/ui-principles.md).

Keep presentation behind `Services/DesignerSessionAdapter`. All model, agent, MCP, device API and LVGL preview operations belong to `NaCBORUI.Designer.Core`; do not add independent HTTP, OpenAI or JSON-RPC clients here. The provider key is stored only with MAUI `SecureStorage` and must never enter project JSON, preferences, logs or assets.

Targets are .NET 11 Android (API 24+) and unpackaged Windows. The opt-in Windows-only NaWServer MCP listener may bind loopback as documented at repository root. No other listener or iOS/Mac target is part of the app.

Owner baseline 2026-11-15: all new and maintained Designer .NET projects use
.NET 11, including libraries, demos and tests. Do not introduce net10.0 projects.
Keep AI/manual editing simple: explicit read, preview and save, last writer wins.
Do not add merge/conflict workflows or a locking framework. Preserve ordinary
validation and connection identity checks. Drag/drop routes and compatibility
belong to the shared App/Interaction/DesignerDragRegistry, including tap alternatives;
individual components only publish references or execute the returned command.

Run SPLA network/stream operations outside the WebView/UI synchronization context.
Android's native HTTP/SSE path can throw NetworkOnMainThreadException there even
when mock transport tests pass. Marshal presentation updates through the UI dispatcher.
See docs/reviews/REVIEW_20261109_maui-real-chat.md at the repository root.

Owner UI correction 2026-11-09 (latest): diagnostic controls stay permanently
visible as a matrix. Level numbers occur once in its header, followed by four
aligned rows: frame switch, frame color, fill color, fill switch. Never put these
controls in dropdowns/popovers/details. A single G/F checkbox beside px and alpha
selects type instead of depth; no per-level mode row. Native color pickers are
normal field editors. Keep labels terse; explanations belong in tooltips.

Designer is a shipped general-purpose tool in tools/designer, not an example.
The desktop chat/preview divider is pointer/keyboard accessible and persists its
ratio. Interface text uses shared EN/RU .resx resources via UiText; language changes
must not reset drafts, attachments, chat, connection, target project or debug state.

Before extending manual editing or workspace modes, read the
[workspace plan](../../../docs/plans/PLAN_20261115_designer-workspaces.md)
([RU](../../../docs/plans/PLAN_20261115_designer-workspaces.ru.md)). It separates
owner-approved boundaries from proposed layouts and records the first slice.
Keep the shared JS codec and Razor/C# editing logic, reuse the existing session,
and preserve Windows/Android. Studio keeps LVGL in the center and uses reusable
edge docks for its tools. Its property inspector follows the web editor's shared
metadata and uses the target's published resource catalog for fonts.

When validating authoring, restrict the test to what the selected model can
access in its actual Designer session. Follow the root AGENTS.md stock
authoring acceptance rules. Prefer small screen, style and node operations
available in the tool catalog. Record missing operations and model failures
at the step where they occur. External generators and shell or source edits
cannot be used to finish the test scenario.
