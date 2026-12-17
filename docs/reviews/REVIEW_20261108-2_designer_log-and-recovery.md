# Agent Log, Display Bounds, and Reset to Base

[Русский](REVIEW_20261108-2_designer_log-and-recovery.ru.md)

Verification 2026-11-08. Added Log / Screen Preview tabs below the prompt. Log data flows through the same Node bridge → `HostAgent` → readonly `DataRegistry` → CBOR WS; there is no new listener or parallel API. Up to 48 entries, up to 1024 UTF-8 bytes per entry, and 12 KiB JSON total. Older entries are evicted. Published: tool name and intent, result, error, and reply; full arguments/project, images, and key are not recorded. DPAPI config does not persist the log.

The Home icon displays the saved project's `entry` without reset/save. A separate button in settings performs a confirmed reset with revision, then displays the base `entry`. Base is read-only; confirmation and reset were verified only on a temporary test project. No data in the owner's work was reset.

While investigating a report of a missing layout, saved `screens`/`styles` matched the base, `changed=false`. The agent had opened a standalone `canvas` instead of the root shell; the common screen was restored by standard `show` without saving or resetting. Updated agent instructions: account for container navigation and do not declare empty `events` without `action`/`write`/`navigate`.

Verified:

- Release C++, Vite, workspace 371/371, assistant unit 27/27 — PASS.
- Native log: 32 entries, MCP whole/field and HTTP snapshot, boundaries of 49 entries / 1025 bytes, progress/final/late semantics, absence of log after restart — PASS.
- Chromium: 48 entries via real `DataRegistry`/WS, scrolling to the end and preserving manual scroll position, absence of BMP requests in Log — PASS.
- Preview: real 1280×800, aspect 1.6, frame, and high-contrast outer background — PASS.
- Home preserves revision; cancelled reset preserves project; confirmed reset restores the exact original base of the temporary project — PASS.
- A real free model request invoked `get_project_status` via MCP; the log contains tool intent, result, timestamp, and reply about shell/raster — PASS.

The log is operational and bounded, not a durable audit. OS/file access was not added; MCU/NTP were not touched. Measurements and snapshots are only in ignored `local`.
