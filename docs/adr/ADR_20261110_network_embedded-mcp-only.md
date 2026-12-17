# ADR: MCP Embedded Strictly Inside the Target Application

[Русский](ADR_20261110_network_embedded-mcp-only.ru.md)
Status: accepted by direct owner instruction on 2026-11-10.

This decision supersedes the parts of earlier ADRs concerning a PC-side MCP
bridge/intermediary. Previously accepted `ProjectService`, `DataRegistry`,
JSON/CBOR contracts, and the preview/save separation remain in effect; old
statements about bridge processes are no longer the direction.

MCP must execute inside the target demo or firmware. `NaWServer` provides the
listener, and handlers use the existing native services and limits. Separate
bridge processes, HTTP gateways, and fallback servers are not permitted. The
MAUI designer retains the SPLA HTTP MCP client for a compatible target.

As of the decision date, only the HTTP/WS API and the editor existed. The
embedded Windows MCP and the separate permission for an opt-in endpoint in
Windows Designer are recorded in the [current guide](../readme_mcp.md).
