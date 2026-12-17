# MCP Verification for Bindings, Events, and Nested Pages

[Русский](REVIEW_20261023_codecs_mcp-runtime.ru.md)
> The MCP results in this report apply to the previous implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).


Date: 2026-10-23. Base commit: `03f027e`. NTP and firmware code were not changed by this task; no new flashing was performed.

## Change

Shared `packages/project-codec/data-client.js` uses the existing `/api/data` and screen-codec validators. There is no second DataRegistry, application action handler, or navigation mechanism. An event with instance enters the existing LVGL callback; configured navigate is executed by MCU runtime. MCP does not add a dedicated direct container switch.

Queue acknowledgment, execution result, and unconfirmed outcome are distinguished. POST is not retried; failure to read the result does not lose the ID of the accepted command. Unknown/evicted result is not considered success. Value schemas, writable flags, and paths are validated by shared functions; the application remains the final owner of validation and execution.

## Automated Checks

- Full JS suite: 285/285. Includes DataClient: CBOR, deferred receipt, application failure, no automatic retry, lost result, transport bounds, shared schema/path validation, and scoped event.
- Real stdio MCP with HTTP testbed: 8/8. Verified independent flags/annotations, contracts, known/unknown, typed actions/writes, root/child event, rejection of stale target, fetching result, preserving bindings/events/views/navigation across compile/decode/preview/save/read, and rejection of invalid references.
- `contract:check`, editor production build, and `git diff --check` passed. New frontend bundle `index-wlt-Wu0F.js`.
- Logs: `local/mcp-final-js.log`, `local/mcp-final-stdio.log`, `local/mcp-final-contract.log`, `local/mcp-final-build.log`.

## Real MCU

Via a real stdio process, read capabilities, contracts, data, and project status of ESP32-S3 `192.0.2.1`. Received 5 sources, composition v1, root instance 9, and content pageInstance 10. Saved revision `6c619acc862edd0e` did not change. Read-only startup did not register mutating runtime tools. Artifact: `local/mcp-runtime-hardware.json`.

Then, with the data group enabled, sent exactly one `send_event(node=nav-0,event=clicked,instance=9)` for the already selected page. Before sending, verified matching shown/saved revision and no concurrent display switch. Received receipt id=1, state=completed, ok=true. Display and revision before/after matched; bindingErrors/queueDropped/rejectedEvents=0. Artifact: `local/mcp-runtime-event-hardware.json`.

The first run of the hardware scenario ended with an HTTP timeout before sending the event. The initial 6 seconds in MCP was shorter than the allowed server-side wait for a UI command; MCP HTTP timeout was aligned with shared ProjectClient (15 seconds). The cause of the one-off network delay was not established. The next run passed. Commands in an indeterminate state were not retried. Verification of write_source/invoke_action commands was performed on the HTTP testbed; real BLE commands were not invoked, radio and project were not altered. Physical touch is not verified by this.

## Entry Screen Loading and Web Server Restart

At the owner's additional request, only the project's Vite server on `http://127.0.0.1:5298/` was restarted, HTTP 200 confirmed.

Found: on load, ScreenWorkspace preserved the old selected ID or selected the first list item. Therefore, manifest.entry=shell, recorded last, did not become the current screen. Now initial selection and project replacement prefer manifest.entry. Simply editing the startup field does not switch the current editor. A separate regression checks a startup page at the end of the list and reloading while another screen is current.

Verified in Chrome on an isolated origin `http://localhost:5298/`, without replacing the user draft on canonical 127.0.0.1:5298. Opened the saved MCU project: six pages, entry shell; displayed "Shell · time, network, and pages", status bar, container, and five bottom buttons. Screenshot: `local/mcp-entry-shell-ui.png`. When opening in the editor, nothing was saved to the MCU and no preview was sent.
