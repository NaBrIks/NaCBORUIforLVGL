# NaWServer, Licenses, and Initial Commit Preparation

[Русский](REVIEW_20261023-2_network_nawserver-integration.ru.md)

> MCP results in this report refer to an earlier implementation.
> Current connection methods are described in the [MCP guide](../readme_mcp.md).

Date: 2026-10-23.

## Completed

- The demo uses the **NaWServer** component, `<NaWServer/...>` includes, the `NaWServer` namespace, and the `NaWServer::Server` class instead of the previous `IDFWebServer`.
- Project and data HTTP adapters were moved to `integrations/nawserver`; routes, schemas, queues, and API semantics were not changed.
- `EXTRA_COMPONENT_DIRS` and PlatformIO paths in two build scripts point to the sibling `NaWServer` folder. Support for explicitly setting `CoreDir` is preserved.
- Standalone core, codecs, and MCP are MIT-licensed; frontend and hardware example retain GPL-3.0-only. Added root LICENSE, LICENSES.md, and npm metadata. Dependency versions were not changed; ESP-IDF updated `manifest_hash` in the lock file when switching the server component.
- The main README and npm description are written in English; `readme.ru.md` contains the Russian overview. Noted the privacy of the server dependency and the requirement for access when building the demo.
- `.gitignore` was extended with private keys, local settings headers, Python environments, caches, and CMake outputs. Checked 19 excluded paths and 9 preserved source files; no tracked files match ignore rules.

## Why the Demo Is GPL

NaWServer declares `GPL-3.0-only` in its `idf_component.yml`; the server is linked into the combined firmware. In addition, the board/display code and editor shell are adapted from the GPL project ESP32-yaidfws. Renaming the dependency does not change these terms. MIT licensing of the standalone core does not override GPL for the distributed combined demo. Original notices and licenses are preserved; historical reports and attributions continue to use the earlier source name.

## Verification

Changes are intended for a single initial commit. No remote repository was created; publishing and device flashing were not performed. Actual build logs and local settings remain in ignored storage.
