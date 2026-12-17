# Verification of Web Studio and Windows Assistant — 2026-11-08

[Русский](REVIEW_20261108_web_llm-studio.ru.md)

> The MCP results in this report belong to the previous implementation.
> Current connection modes are described in the [MCP guide](../readme_mcp.md).


## Result

Graphical `/editor/` contains Work and Settings. In Work, the full-width prompt bar is on top, and real LVGL is below. API, key, model, free-only, and text filter are in Settings. A single controller survives switching between pages; a new key and prompt draft are not lost. The manual universal editor is accessible from Settings via a separate link.

The process has visible stages and a local timer. A compact line is reserved in advance for status/error: its appearance does not shift the preview. Reply and details open via `ⓘ`; a missing glyph for this icon was fixed. Completion error is read from actual `status` after `completion`, eliminating a race between separate `busy`/`completion`/`status` WS messages. HTTP code and bounded provider reason are transmitted without the full response body and without the key.

The model catalog is filtered before pagination. Each output is bounded to 64 models and separate byte budgets; `assistant.model_page` reports `{offset,total,shown}`, writable `assistant.model_offset` selects the next slice. Prev/Next are accessible via the existing `DataRegistry`/API. Full `title` and `ID` of the selected model are visible and copyable; `title` and `ID` are also shown in each option, because the provider title alone may not contain the model size; absence on the current page is not misrepresented as model unavailability. Default ID of a new configuration is `qwen/qwen3.8-27b:free`; existing user selection is preserved.

Host reports intermediate stages over the previous private CBOR bridge. Progress does not remove a pending job, increment completion generation, or represent the operation as finished. Confirming cancel does not clear `busy` until the original job finishes. Actual values and errors go to the browser via existing CBOR WS.

Shared instructions and MCP tool descriptions reside on the host. Current capabilities, catalog, and project remain on the runtime; the device does not store the entire reference for the model. See [knowledge separation](../readme_graphics.md). "LVGL C API Reference" consists of generated C signatures of the pinned library, not the list of application HTTP/MCP calls.

## Project Preservation

The Windows wrapper over `FileProjectStore` saves the compiled base by its revision. After updating authored JSON, the effective user project is migrated by the same `ProjectService`; its documents and revision are preserved accurately. Durable changes are published after a successful LVGL screen load. An old store without cache allows a one-time exact `--base-recovery`; an invalid base does not reset changes. Native base fingerprint verification is not weakened. This is an on-disk host feature, not a cache of screen instances and not a change to microcontroller memory.

## Verification

- Workspace JS: **353/353**, MCP: **9/9**, assistant unit: **20/20**.
- `contract:check`, Release C++, and production Vite — PASS.
- Native host progress: pending, cancel, late/duplicate replies — PASS.
- Native assistant: in-memory provider → real stdio MCP → NaWServer → `ProjectService`/LVGL, project/events/bindings — PASS.
- Native host settings: real DPAPI, filters, save, and restart — PASS.
- Native base migration: switching base A → B preserves the exact user project, revision, and styles; reset restores B; recovery and rejection with unchanged SHAs of both `changes` banks — PASS.
- Native API regression: HTTP/WS/MCP, Unicode store, and exact file set — PASS.
- Real Chromium: Work 1920×1080 and 1000×760 without horizontal overflow; prompt bar on top, BMP preserves aspect 1.6. Icon `ⓘ` is actually visible.
- Settings pauses BMP; endpoint/key/prompt drafts survive transitions. Filter does not save half-typed endpoint/key. Real catalog pages: 1–64 → 65–128 → exact return 1–64; full 550B title/ID is readable.
- Real save and fetch failure verified in isolated host without paid completion. Stage is visible, timer incremented 0 → 1 s, Stop active during request; error matches backend and stays visible after reload. Geometry of prompt, status line, and frame before/after success/error matches exactly.
- Live upgrade: preserved full project, its revision, key presence, and model selection; repeat normal startup without recovery — PASS, `bindingErrors=0`.

Measurements, snapshots, test configs, and raw diagnostic replies reside only in ignored `local`. Paid completions were not run. Test provider is injected in memory; no extra HTTP/WS listener or UI engine exists. Hardware firmware, MCU, NTP, camera, and Windows mouse/keyboard input were not touched.

## Limitations

Current screen view is transmitted as bounded BMP up to 5 frames/s, not a video codec or WebAssembly. This is an online mirror of real Windows LVGL; pointer input is processed by the same runtime. For MCU, image transfer protocol and agent host require separate selection. Real data catalog is already filtered on the API; parts of capabilities are still filtered by the host after fetching full capabilities. Availability and quality of an external model depend on the provider; free-only does not substitute a paid model for an unavailable one.

## Refinement: Menu, Images, and Provider Routing

Restored the persistent left menu with two items Work / Settings on the shared app-shell/sidebar. Prompt is multiline, Enter adds a line, Ctrl+Enter sends. Images are pasted from clipboard or selected via file picker; thumbnails and removal exist, drafts survive page switching. Errors wrap without ellipsis in three pre-allocated lines with internal scrolling. Preview does not shift from a message.

Images are transmitted through existing `DataRegistry` actions and CBOR API in chunks of 2048 base64 characters; shared HTTP/registry limits were not increased. Data resides in a bounded private `HostAgent` buffer, then in multimodal user content `image_url`; image content is excluded from project, DPAPI config, snapshots, and WS. Up to four images, 96 KiB each after processing, long side up to 1024 px. A model with known text-only input is rejected prior to completion. See [image path and verification](../readme_display_feedback.md).

Cause of the verified HTTP 404: with `provider.require_parameters=true`, unsupported `parallel_tool_calls=false` was passed. Parameter removed; local tool execution remains sequential. Free-only check and `max_price=0` preserved. A real free control request through the running application completed with reply `OK`; the previous prompt was restored, and project and selected model were preserved.

Re-verification: Release/Vite PASS, workspace **364/364**, assistant **23/23**. Chromium: sidebar, Enter/Ctrl+Enter, PNG chooser/paste, resize, draft, remove, SVG rejection, real chunked upload, and closed endpoint error — PASS. Full error text wraps; frame geometry before/after message matches.

Native upload E2E: **327 checks**, real MCP → NaWServer → `DataRegistry` → private `HostAgent` payload, including four images and absence of blobs in snapshots. Native progress regression — PASS. Test processes terminated; user demos are running.
