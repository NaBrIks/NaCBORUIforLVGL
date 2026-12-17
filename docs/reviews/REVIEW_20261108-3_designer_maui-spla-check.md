# MAUI Windows/Android and SPLA Integration Check — 2026-11-08

[Русский](REVIEW_20261108-3_designer_maui-spla-check.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


The state below refers to the initial check. A real authorized chat was later verified on both platforms: [2026-11-09 report](REVIEW_20261109_designer_maui-real-chat.md).

## Implemented

The MAUI Blazor Hybrid application resides entirely in `tools/designer`. Presentation/platform storage are here; history, OpenAI-compatible/OpenRouter, SSE/tool-call decoding, agent loop, and MCP are existing SPLA projects via `ProjectReference`. SPLA sources were not modified. The existing SPLA Vue chat was examined, not copied: it is coupled to the Vue store and service protocol and is not a Razor component. Analysis and boundaries — in the [guide](https://github.com/NaBrIks/NaCBORUIDesigner).

User interface: multiline input at the bottom, history upward, New Chat, Markdown, standard/detailed display, images and JSON via system picker, endpoint/provider/model/MCP settings, model search, ID filter with `:free`, timer, persistent status line, error details via `ⓘ`. Changing the reply display mode does not alter the system prompt. Full LVGL frame, refresh, and preview expansion are provided. The current frame is an image of the real target, not a second rendering engine.

## What Was Verified

| Check | Result |
|---|---|
| Windows, .NET SDK 10.0.403, MAUI 10.0.110 | Build and real launch; 0 errors/warnings |
| Android x64, API 35 emulator | Full APK installed and launched; 0 build errors/warnings |
| Android ARM64 for phone | Full development-signed APK built, about 48 MB; physical phone not tested |
| SPLA Core | 16 integration assertions through real SPLA transports and in-memory `HttpMessageHandler` responses, without a second listener |
| History/images/tools | Model → tool → model, second message with prior context, user image preserved after feedback frame |
| MCP live | SPLA discovered all 19 tools, read project status and real LVGL PNG |
| Windows/Android app live | Connection to native NaWServer gateway, 1024×640 frame of original 1280×800 display |
| Android system attachments | Selected JSON and PNG via DocumentsUI; both visible in draft, PNG decoded as 948×958 |
| OpenRouter catalog | Retrieved 461 models through SPLA without a key; list not truncated, search and `:free` work |
| Connection failure and successful recovery | Composer position and size match before/after; full error available on request |
| SecureStorage | On both platforms, a non-secret fixture string survived restart and was then deleted; no real key transferred |
| Target project | Reading/frames/New Chat do not replace or save the project |
| Gateway | Same MCP SDK/handlers; stateless HTTP body test passes; C++ Uncrustify check passes |
| Sources | New directories checked for keys, private IPs/paths; APK/bin/obj/keystore excluded from Git |

Raw evidence, logs, snapshots, and APK SHA256 are stored only in ignored `local`. Standard Windows framework-dependent target works cleanly. Forcing a global RID `win-x64` for multitarget restore requested a missing `Mono.win-x64` runtime pack, so the verified Windows command does not specify such a global RID. Existing SDKs/services were not reinstalled for this build.

## Acceptance Boundaries

A real authorized LLM request from MAUI was not executed: no key was configured for the new client. Model/tool-loop/context verification was done in an integration test with real SPLA code; public catalog and MCP were verified over a real network. This must not be misrepresented as an already completed paid generation from Android.

This check used the former NaWServer relay. Current connections are listed in the [Designer guide](https://github.com/NaBrIks/NaCBORUIDesigner#target-connection-modes).

Cancellation stops client waiting: completed changes remain preserved, while an in-flight network write may complete later. Do not repeat a write without reading target state. Unfinished tool batch history is cleared by standard SPLA `TruncateTo`. Reconfiguring connections during a request is disallowed.

On Android, the first catalog fetch attempt recorded `Connection failure`. An explicit retry with the same SPLA client successfully returned 461 models; WebView also received HTTP 200. The root cause of the initial network failure was not determined; HTTP handler/TLS verification and system network settings were not changed for it. The application keeps diagnostics accessible and allows retrying catalog retrieval.

Additionally, two checks of real `MarkdownRenderer` passed: ordinary Markdown is formatted; raw HTML/`javascript:` links/generated event attributes are not executed. Chat mode does not render empty assistant cards from intermediate tool calls: tools stay in the detailed log. The list of methods and events are not filtered.
