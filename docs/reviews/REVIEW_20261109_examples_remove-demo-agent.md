# Removing the Agent from the LVGL Demo

[Русский](REVIEW_20261109_examples_remove-demo-agent.ru.md)
> MCP results in this report refer to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


Removed the Node tool loop/chat, C++ `HostAgent`, `assistant.*` registry, LLM/key forms in LVGL and the browser, DPAPI adapter/`crypt32` linkage, `--assistant-store`, unused `assistant-budget`, and tests/guides belonging solely to the former assistant. Dated reviews remain historical records, not current operating instructions.

Preserved `ProjectService`/`DataRegistry`, schemas, generator, events, nested pages, graphics, NaWServer HTTP/WS, MCP, native frame/pointer, and base migration. `/viewer` is view-only, `/editor/` is the shared editor without its own agent loop.

EN/RU instructions and JSON references were moved verbatim into `tools/designer/prompts`. `Designer.Core` embeds them from there; `get_ui_reference` and `tools/assistant_reference.mjs` use the same documents. LLM/agent/MCP execution stays in SPLA. `AGENTS.md` establishes coordination of independent subsystems and the new stack; demo/prototype/test are no exception.

## Verification

- 357 JS tests, `contract:check`, and frontend production build passed. ABI did not change.
- Native Windows Release built. The pre-existing `size_t` warning in `sample_image.hpp` is unrelated to this change and was not fixed.
- `test-graphics`: five pages, 19 samples, four schemes, remote, empty-canvas MCP authoring, and events work.
- `test-native-view`: NaWServer, BMP/frame, pointer hit-test, MCP events and pixel modification via binding, watchdog, and frame limit passed. Assistant sources/actions are absent; `protect`/`unprotect` operations are unavailable.
- `test-layout-debug` and `test-base-migration` passed: geometry/revision, refresh, and user project preservation are intact.
- 40 SPLA Core assertions passed; Windows Designer built after moving resources. Real SPLA HTTP MCP: 20 tools, project status, `get_ui_reference`, and PNG. No requests were made to an LLM provider. Android ARM64 built; a physical phone was not used in this acceptance.

## Live Project and Keys

Base update intentionally preserves the exact prior user project. Therefore the old `Settings` became an override referencing removed `assistant.*`. The saved catalog before updating confirmed `origin=base` for that page. Via existing `reset_project_changes`, only `screens/settings` was reset, followed by refresh. The full project/changes were not reset.

The hash of the user canvas matched before and after; the selected settings and diagnostics were preserved. The new page was verified by frame; Designer connected without errors. On the report date, the former bridge was restarted for the reference docs path; on 2026-11-10 it was removed.

Only `graphics-assistant.dpapi` in the standard Windows demo folder was deleted; it is not recreated. The hash of the separate Designer `SecureStorage` matched before and after. The key value was neither printed nor moved. Projects and schemes were not deleted. Measurements and captures are only in ignored `local/`. MCU/S3/NTP were not touched.

SeMaps `e_windows_player` was updated via MCP; both views `unsaved=[]`, `check` passed.
