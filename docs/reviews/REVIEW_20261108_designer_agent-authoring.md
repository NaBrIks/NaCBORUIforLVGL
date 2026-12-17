# Verification of Standard Model Requests and Shared Context

[Русский](REVIEW_20261108_designer_agent-authoring.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


Date: 2026-11-08. Windows, real NaWServer, existing stdio MCP, shared codecs, and real LVGL. MCU and NTP were not touched. Results apply to specific prompts/models and do not promise quality of an arbitrary provider.

## Historical Changes and Experiments

- Shared host instruction extracted to `assistant-system-prompt.md`; `readAssistantGuide` reads it before a new request in `role:system`. Latest version 2026-11-08.5. Rules for JSON, local coordinates, layout/flex/grid, transform, resources, states, data, saving, and nested display; without a recipe for the tested UI. Aliases, enum names/values, and overlapping compound methods are taken from the shared style contract, not copied into a second table. A full screen example is compiled by a separate test. The log shows the version and size of the text actually transmitted.
- The `document` parameter of existing MCP tools explicitly specifies: JSON object, not string. Validation and codecs remained unchanged; the model's response is not auto-repaired and is not accepted on type error.
- Missing/duplicate `node.id`, `children`, and tree limit errors now include the `root.children[N]...` path in the source document. This is shared codec diagnostics, not a coordinate hint for a specific screen.
- Completion is awaited up to 120 seconds within the previous total 3-minute deadline; previously one slow response was capped at 45 seconds. Catalog — up to 45 seconds. Up to 8192 completion tokens accounting for the declared maximum of the selected model; optional reasoning is turned off only upon direct metadata confirmation. An incomplete response with `finish_reason=length` is not applied.
- A large complete JSON in a text response is explicitly rejected instead of truncated; the full document must go as a structured argument to an existing tool.

## Measured Experiments

Early variants with concrete coordinate hints and manual display orchestration are not counted as autonomous model work. They are kept only as diagnostics. They revealed confusion between container and screen coordinates, old flex under absolute layout, and clipping of a scaled clock.

On owner-selected `qwen/qwen3.8-27b`, a standard request was run from a smart home panel image. The first attempt hit the 45-second HTTP timeout; a retry with the new timeout passed `document` as a string twice and terminated by the overall deadline. Both attempts — failure; saved revision did not change.

Next, a standard request ("button `'Запуск'` (Start) centered with shadow, without action, keep menu and status bar, save and show") passed. The verifier did not edit JSON and did not hint coordinates/styles/tool order. The model self-corrected Node ID rejections, saved the document, and showed the child page through the shell. About 64 seconds, 15 model rounds; this is a functional success, though still an excessive path for a simple task. JSON 1175 bytes, shared CBOR 573 bytes.

Real LVGL frame: button completely centered, label readable, shadow visible, menu/status bar preserved. `display.revision` matches saved; child `canvas` selected, no load errors. Remaining `screens`/`styles` match initial state. The model's response honestly separated runtime verification from visual inspection.

Qwen's self-analysis cited lack of a fresh frame, an exact resource catalog, and container bounds. The idea of pixel-exact extraction of all reference parameters is unnecessary: the goal is autonomous layout inspired by the reference, not an exact copy of the image. The model's explanation is verified against the log and is not treated as a proven cause. Its long analytical reply hit the previous 4096-byte text channel; the last part was not preserved. That is not a CBOR document or MCU limit.

## Verification and Limitations

Assistant unit 29/29, MCP 9/9, shared screen codec 12/12 — PASS.
Overall workspace check before the last diagnostic test 373/373 — PASS.
Link check, `git diff --check`, and local secret audit — PASS.
Final results of subsequent experiments are appended separately, not retroactively.

Each prompt starts a new dialog. Now the model can retrieve a fresh screenshot via `get_display_frame`: real NaWServer BMP is converted by the MCP host to PNG, passed as `image_url` after all tool replies of the current batch. Old feedback image is evicted, original references are retained. A longer instruction alone does not guarantee tool-call discipline and layout quality. Hardcoded layout fixes and a new network stack were not added.

Prompts, logs, normalized saved JSON/CBOR, and frames are only in ignored `local/design-stages`. The reference article is not included in public resources. Commit and publication were not performed for this iteration.

## Subsequent Feedback Checks

Real Qwen received the frame and itself listed defects of its complex layout: unsupported icon characters, light backgrounds with light text, and sizing issues. Save and show were confirmed; layout quality was not accepted. The next general request for refinement ended with a 120-second provider timeout without writing. Another attempt hit invalid `align_y`, then overlapping padding; having exhausted rounds, the model printed an XML-like pseudo-call instead of a real tool call. It was not executed. Now this is an explicit error rather than a successful text reply.

Added general rules to the system context for LVGL glyph coverage without browser font fallback, full exact style property names, compound properties, and forbidding overlaps within one `props`. No coordinate hints for any specific layout. MCP JSON now enters the model without redundant string escaping of the content envelope.

Native verification of in-memory model → real MCP/NaWServer/LVGL passed 7 rounds / 10 calls with two real PNG frames, batch ordering, and eviction of the first frame. Host raw decoder confirmed for RGB565 LE/BE, mono1 MSB/LSB, RGB/BGR/BGRX, including stride, BMP orientation, and Full HD. MCU capture/wire is not implemented by this.

Separately reproduced `ECONNRESET` on a reused HTTP socket at device idle timeout. The MCP client uses `Connection:close`, does not modify the server, and does not retry mutations. Restarting Windows after the update preserves exact project/revision/model and key presence; `bindingErrors=0`. Measurements remain local only.

## Summary of Current Iteration

Workspace 391/391, MCP 10/10, frame encoder 13/13, and Release frontend build — PASS.
Native E2E after final changes — PASS: 7 rounds / 10 calls, real PNGs from LVGL, shared MCP, event/counter/binding, batch ordering, and frame eviction.
Link check, diff whitespace, and audit of 646 source files/history — PASS.

Confirmed that `role:system` received version 2026-11-08.5 and 35735 UTF-8 bytes of the allowed instruction. A subsequent general request to make the current panel readable produced an early final plan reply: Qwen recognized unsupported emoji and promised to check resources/frame, but called no further tools. No new writes occurred. This is not a successful autonomous refinement. The complex layout remains unaccepted; the autonomous simple button example is confirmed by a separate stage.

Shared system context and a real visual feedback channel are ready. Their presence does not prove quality/discipline of a specific external model. No manual fixing of the result on behalf of the model took place after the owner's clarification. Prompts, snapshots, and normalized JSON/CBOR of each stage are stored locally; the original image from the article was not added to Git.

## Current Instruction After Owner Clarification

Version 2026-11-08.14 replaces the detailed instructions described above. Retained: LVGL purpose, JSON examples for layout and style, Grid/Flex priority, and brief API semantics. Removed: styling recipes and fixes for the tested layout, automatic insertion of contract tables, and reasoning override. Design is free within the request and runtime capabilities. Both JSON examples are checked by shared codecs. Additional Qwen runs were stopped; further model comparisons are performed by the owner. Historical failures above remain failures.

## Authoring JSON and Cleaned-up MCP — Summary of Current Refinement

System instruction 2026-11-08.15 explains that the agent creates LVGL layout/styles in JSON and includes a link to the official LVGL documentation. Nesting, methods, events, and data are described without a binary protocol. The colored Grid 2×2 example has two buttons, a checkbox, and a textarea for entering a number as a string; pedagogical sources/actions are not represented as existing in the application.

Two complete separate layout/style references are included in `role:system`: 12 built-in types, 26 component methods, 8 common methods, 138 style methods, enums, and JSON mapping. Documentation projection is verified through real codecs; it is not an internal converter contract. The generator is wired to `contract`/`contract:check`. New native components are available via device metadata.

Removed `get_contract`, `compile_document`, `decode_document`, `section:all`, and duplicate `section:data` from MCP. Instead: `get_ui_reference` and `validate_document`; `get_device` outputs authoring JSON shapes without opcodes/signatures/ABI. Converters continue serving the same API/editor. There is no code for a specific layout.

Verified: 394/394 workspace, 10/10 MCP, hidden native Windows end-to-end with test provider and real MCP/NaWServer/LVGL, native catalog and history, schemes, and style layering. Paid model runs were not launched. MCU untouched.

## English Instruction and Real Permissions — Owner Clarification

Version 2026-11-08.16. Three Russian originals saved as `*.ru.md`, alongside English translations `*.md`. Only English versions and English budget service strings are sent to the model; MCP also returns the English reference. References are now maintained as editable documents. Completeness/example checks do not overwrite the Russian original or translation.

By direct instruction of the owner, previous `demo`/`ui`/`assistant` name filters for diagnostic actions/writes/events and the second static MCP tool list were removed. Tools are fetched from `listTools` of the configured MCP. Ordinary checks of real catalog/types/writable/instance/queue apply; server-side group flags are preserved. In hidden Windows e2e, verified `write_source` `assistant.prompt` and `invoke_action` `assistant.images_clear` via real MCP/NaWServer/registry, then saving a button, event and binding, LVGL snapshot: 7 model rounds / 12 tools. Provider was a test provider; paid model requests were not run.

394/394 workspace, 10/10 MCP, `contract:check`, and all JSON examples of both translations passed. English system text: 54373 bytes, with initial service budget approximately 54488 bytes instead of the previous 62716. Tool schemas are transmitted separately.

## Inter-Message History and JSON Attachments

Added host module `assistant-chat.mjs` and history page `assistant.chat` via existing `DataRegistry`/WS. External host stores user/assistant/tool messages, images, and JSON between submissions. Does not re-insert system prompt into history; uses current English instructions. Only the latest LVGL feedback frame is retained; user references remain. Unfinished tools after cancellation receive an `unconfirmed` response without automatically repeating the action.

"New Chat" button and paged viewing use ordinary actions. Photos and JSON are not transmitted through the public history source; it carries text and filenames. JSON itself goes as a text part of model user content via the existing private chunk transport, and is not applied automatically. Browser accepts readable JSON up to 1 MiB; normalized document is limited to 64 KiB. For a model without vision, JSON works.

Verified: 398/398 workspace; dedicated checks for history, image in next message, JSON text-only, new chat, recovery after interrupted tool batch, and paged retention of entries. Built and launched real Windows LVGL/NaWServer; native MCP end-to-end of events/binding and PNG feedback passed.

Web acceptance was performed via a separate headless Chromium without controlling the owner's mouse and keyboard. After explicit owner permission, Qwen/OpenRouter received an image and the real previous JSON, then a second message without new files. The model preserved the marker and read the title/ID of the previous JSON. It read the time on the original image as 17:33 instead of 17:32: the visual recognition error was not counted as a success. Page reload preserved all four messages; "New Chat" changed the id and cleared history, preserving project revision `186784242627022e` and `bindingErrors=0`. Acceptance materials and snapshots remain only in ignored `local/chat-evidence`.

An independent new chat received only the three English documents, a reference, and MCP, without project code or history. It created/saved a real UI, found the clock itself via the catalog, then applied 18 instances of MIT Tabler as geometry in JSON. The parent chat did not fix this layout's markup. The source image of unknown license and third-party chat artifacts were not added to public Git.

Current implementation boundary: history lives in RAM of the host process and survives browser reload, but not Windows application restart. The UI project is persisted independently.
