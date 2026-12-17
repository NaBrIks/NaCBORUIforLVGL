# Removing MCP Bridges and Target Boundary

[Русский](REVIEW_20261110-2_network_embedded-mcp-boundary.ru.md)
Date: 2026-11-10. By direct instruction of the owner, standalone MCP bridges on PC were removed. Their installation/launch commands, client configurations, phone redirection to such a bridge, and active links to its sources were removed from the guides.

MCP must run directly inside the selected demo or firmware on top of NaWServer and the shared `ProjectService`/`DataRegistry`/`StyleService`. At the time of this edit, the embedded endpoint is not yet implemented. The HTTP/WS API, viewer, and shared editor continue to be independent interfaces and are not claimed as an MCP server. The SPLA HTTP MCP client in MAUI remains a client of a compatible target.

Dated results of previous MCP checks are marked as history of the removed bridges. They are not instructions for re-running or acceptance of the new embedded MCP. Earlier ADRs were not rewritten; the portion relating to bridges is superseded by the [new decision](../adr/ADR_20261110_network_embedded-mcp-only.md).

SeMaps MCP is absent from the current toolset. Registry/views were not modified manually; the [map guide](../readme_semaps.md) explicitly notes that previous node descriptions were updated via SeMaps MCP; `semaps check` passed. No new hardware or native MCP acceptance is claimed by this documentation edit.

## Verification Performed

Windows MAUI Debug (.NET 10): build without errors/warnings. SPLA Core tests: PASS, HTTP client/orchestration/queue/Markdown preserved. Frontend build, `contract:check`: PASS. JS suite: 358/358 PASS, including prohibition of returning the external MCP adapter and its launch configs. Six native API/runtime regressions were migrated to shared direct clients and passed. Bridge processes were stopped; no listeners remain on the previous ports. The board was not flashed by this removal; the previously saved Setup remains on the device.
