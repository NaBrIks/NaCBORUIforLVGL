# MAUI Real Chat via SPLA/OpenRouter — 2026-11-09

[Русский](REVIEW_20261109_designer_maui-real-chat.ru.md)
> MCP results in this report refer to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


Continuation of the [first acceptance](REVIEW_20261108-3_designer_maui-spla-check.md).

After owner permission, the existing key was moved from the demo's protected settings into standard MAUI `SecureStorage` on Windows and the Android emulator. The key value was not written into source code, instructions, APKs, or logs. Saving was performed through the application form; after restart, both platforms read back the saved key. A physical phone did not participate in this check yet.

## Result

Both platforms executed a real request to the selected model `qwen/qwen3.8-27b` via OpenRouter and the existing SPLA OpenAI-compatible transport. The model invoked MCP `get_project_status`, received the status of real Windows LVGL, and named the project/current screen. In a second message without tools, the model accurately repeated the marker from the first: history is preserved across user turns.

These were read-only queries. The project, styles, and target data were not modified. The project revision after the check matches the initial one. Responses render in Markdown, and the successful tool call is visible in the log. SPLA sources were kept unchanged.

## Fix Found by Real Verification

The first Android LLM request failed with `Android.OS.NetworkOnMainThreadException`. Previously working MCP/frame connection and `HttpMessageHandler` tests had not exposed this. In `DesignerSessionAdapter`, launching SPLA network operations was moved to a background `Task`: connection, chat, model catalog, and frame capture. UI updates still run through the dispatcher. A repeat Android request successfully completed the full model → MCP → model cycle, followed by verifying a subsequent message with context.

Windows and ARM64/x64 Android were rebuilt. Updated debug-signed APKs with managed assemblies included were prepared. They do not contain the key and are excluded from Git; the key is already installed only in `SecureStorage` of the verified app instances. On a new phone, the key will need to be entered separately.

Logs, screenshots, APK SHA256 hashes, and raw measurements reside only in ignored `local/maui_designer`. Direct MCU HTTP MCP and the phone offline LVGL renderer remain separate tasks, as before this check. No board was flashed.

During acceptance of a long response, chat auto-scroll was also fixed: programmatic scrolling now runs without smooth animation. Intermediate scroll events from the animation had previously erroneously disabled tracking the latest message. Manually scrolling up preserves the ability to read history.
