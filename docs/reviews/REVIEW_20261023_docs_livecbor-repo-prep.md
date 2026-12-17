# LVGL LiveCBOR: Renaming and Repository Preparation

[Русский](REVIEW_20261023_docs_livecbor-repo-prep.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

Date: 2026-10-23.

## Name and Compatibility

The adopted name is **LVGL LiveCBOR**, and the repository name is `lvgl-livecbor`.
Updated the web page title, editor header, hardware example startup label, README, current guides, npm workspace project name, MCP server metadata, and client configuration example.

Technical names `lvgl_cbor`, `LVGL_CBOR_*`, `@lvgl-cbor/*`, document formats, and localStorage keys are preserved. Drafts do not require migration. Historical ADRs and reports preserve original terminology. The ESP-IDF example determines the component name from the checkout folder: cloning as `lvgl-livecbor` does not require manually editing CMake dependencies. The local folder may be named differently.

## Verification

## Publication Contents

Tracked files were scanned: private network addresses, personal paths, common key formats, URLs with credentials, and secret assignments. The only URL hit is an intentional negative test with fictional `user:secret`. Real Wi-Fi settings, logs, firmware images, builds, and original local snapshots are excluded from Git. The largest tracked files are versioned LVGL references required for documentation; licenses, lock files, ABI, and provenance notices are preserved.

Per the owner's decision, a single new initial commit was prepared instead of the previous history. Hashes referenced in older reports belong to earlier local checks and do not resolve in the new history. A backup of the previous Git history is kept only in an ignored local directory. Publishing and creating a remote repository were not performed.

Per a subsequent owner decision on 2026-10-23, the standalone core, codecs, and MCP are licensed under MIT; scopes are described in LICENSES.md. The main README was translated into English, with Russian preserved in readme.ru.md. Existing GPL-3.0-only notices of the adapted example and frontend are preserved. The secrets check is a content and pattern check, not a guarantee against every possible secret.
