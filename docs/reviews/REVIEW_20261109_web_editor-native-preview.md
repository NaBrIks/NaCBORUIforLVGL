# Layout / LVGL in Shared Editor — 2026-11-09

[Русский](REVIEW_20261109_web_editor-native-preview.ru.md)
> MCP results in this report refer to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


## Result

Real Layout / LVGL tabs with EN/RU labels, `tablist`/`tabpanel` semantics, and Arrow/Home/End switching were added to `frontend`. Layout keeps the existing tools. LVGL embeds the existing `NativeViewer`, accepting the shared connection origin and read-only mode. No new API, network server, renderer, or storage mechanism was added.

Selecting a page or tab does not send `show`/`preview`/`save` or `pointer`. The explicit show button and auto-apply on edits are preserved. When changing connection, old pixels are cleared, stale-generation frames are discarded, and the request is cancelled. Hidden viewing and pause do not request frames; dimensions and limits are unchanged. The standalone interactive `/viewer` is preserved; the pointer queue stores the address of the source device.

## Verification

- `npm run build` — PASS, Vue/Vite build.
- `npm test` — 357/357 PASS.
- `npm run contract:check` — PASS, ABI and bilingual references did not change.
- `node examples/windows_player/test-native-view.mjs PATH_TO_EXE` — PASS: real LVGL/NaWServer, BMP, hit-test/pointer, MCP events/bindings, release watchdog, and frame-limit rejection/recovery.
- `npm run player:test-editor-preview -- PATH_TO_EXE PATH_TO_CHROME_EXE` — PASS: two hidden native players, separate real Chromium, temporary stores; UI served by NaWServer. Received 1280×800 BMP, image completely inside viewport area. Five editor pages and tabs switched; embedded click was not transmitted. Runtime/project statuses of both players matched completely before and after; API writes and screen/component WS commands from viewing were zero. Verified pause/resume, keyboard tabs, address change/reconnect, EN, and 1100 px width without horizontal page overflow.
- Frame request intentionally blocked in Chromium: error status appeared, panel geometry did not change. After lifting the block, frames recovered.
- Actual screenshots of Layout/LVGL and narrow EN view were visually inspected.
- SeMaps live-preview description was updated via its MCP. Both views rendered and saved (`unsaved=[]`); `semaps check` — no remarks.

Measurements and screenshots are saved in ignored `local/windows-editor-preview`, native regression in `local/windows-native-view`. The test does not use system input, the owner's working project, or LLM keys.

## Boundaries

Windows API rejects foreign `Origin`. Verified that selecting the second address sends the request specifically there, clears the prior frame, and does not fall back to the site address. For a positive Windows connection, the editor is opened on the same origin as the API. CORS is not relaxed; successful cross-origin viewing is not claimed. A device without `native_view: true` receives an explanation instead of an empty viewer. MCU/S3 and NTP were not modified; firmware with a new frame endpoint is not claimed.
