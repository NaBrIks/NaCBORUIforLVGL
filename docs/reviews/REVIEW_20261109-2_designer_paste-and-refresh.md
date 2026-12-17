# Image Paste and Composition Refresh Without Reset — 2026-11-09

[Русский](REVIEW_20261109-2_designer_paste-and-refresh.ru.md)
> MCP results in this report refer to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


Clipboard image paste via the standard WebView `paste` event (`Ctrl+V` in the prompt box) was added to MAUI chat. The image becomes the same attachment as a selected file; typed text remains. Plain text pastes normally. Shared limits: 8 attachments, up to 8 MB per image. Errors are accessible via ⓘ. Verified via `ClipboardEvent`/`DataTransfer` of a real WebView and JS→.NET: PNG appeared in attachments, was decoded, and the draft did not change. The owner's system clipboard was not overwritten for verification.

The cause of the page reset was in the refresh operation: after saving, MCP previously proposed reloading `entry` from scratch. The new composition naturally selected defaults. Now `ProjectService::refresh` and `POST /api/project?action=refresh` refresh the current root with active nested navigation. State is tracked by the path of local container IDs and selected page names; `instance ID` is not used for matching. Demo names and tab indices are absent from the implementation.

MCP provides `refresh_project_display`; `save_project`/`write_project_document` also accept `refresh:true` to save and refresh in a single call. By default, saving remains non-visual. `show`/`preview` is an explicit fresh show with initial pages. If saving succeeded and refresh did not, the reply reports `saved` and `refreshError`: there is no need to repeat the write. This does not preserve all LVGL state: object values/scroll positions not bound to sources may reset.

Removed routes fall back to new defaults. Old paths are not applied to a different project. A failed creation of the new root leaves the previous screen intact.

Native composition/project/screen tests passed: depth 4, duplicate instances with identical local IDs, different selected leaves, actual node modification, container removal/renaming, project switch, load error, explicit `show`. JS/MCP checks passed. On real Windows LVGL via MCP, an unmodified document of an open child page was saved with `refresh:true`, then a separate `refresh` was executed: the root and selected child page persisted, instance IDs changed, and project revision remained unchanged. Raw measurements are only in ignored `local`.

As of the report date, the Windows player and the former bridge were running; MAUI was left in a single instance with the new input. SDK/codecs/ProjectService are shared. The MCU HTTP adapter was updated, but hardware build/flashing was not performed in this check. The board is untouched.
