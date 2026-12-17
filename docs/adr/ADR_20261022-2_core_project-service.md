# ADR: Project, Overlay Layer, and Independent Preview

[Русский](ADR_20261022-2_core_project-service.ru.md)
Status: accepted by the owner on 2026-10-22; UI placement clarification — controls live in the "Project" section.

## Decision

A project bundles named screens, shared styles, and a manifest. The editor opens and saves a JSON/CBOR project as a whole. The binary container holds compiled CBOR documents while preserving style ABI v2 and screen ABI v3. PC codecs validate references and compute style ordering.

In firmware, an application-owned `ProjectService` provides high-level `load_screen(name)`, read, and explicit save operations. A base source and one optional overlay layer are attached in application code. Media, paths, FS/SD mounting, and replace/add/remove policy belong to the application. A whole named document is overridden; deletion uses a tombstone marker, and reverting to the base uses `reset`. The overlay layer is bound to the base fingerprint.

Preview executes a separate snapshot of the project. It does not persist changes. Saving does not switch the display. Auto-apply performs preview only. On creation failure, the current screen is preserved.

The HTTP API and host MCP are optional (disableable) service adapters sharing the common model. LVGL operations run on the UI task. MCP separates show and save permissions. Writing requires an explicit command and revision check. Connecting does not push a draft or automatically replace the live copy.

## Consequences

Packaging a project into a single file does not mandate monolithic storage across all devices. A PROGMEM base can be read via views; files and RAM use their respective owners. Shared styles of one project instance do not mix with those of another preview. Specific native examples do not introduce special editor rules.

Resource files, templates, and bindings remain separate future extensions. This ADR does not introduce node patches, arbitrary scripts, or flash writes on every field edit.

Contract and limits: [projects](../readme_projects.md).
