# ADR: Three Designer Connection Modes

[Русский](ADR_20261110_designer_three-connection-modes.ru.md)
Date: 2026-11-10. Status: accepted by the owner.
Extends and partially supersedes `ADR_20261110_embedded-mcp-only`: an explicitly
selected external MCP endpoint is allowed, while automatic spawning of
intermediary processes is prohibited.

## Decision

The primary mode is the direct HTTP/CBOR API. Designer exposes tools to the
model through SPLA `IToolHost`; layout/style JSON is validated and compiled by
the existing JS codecs inside BlazorWebView. Node.js is needed only by the
build toolchain, not at runtime. Networking uses a bounded `HttpClient` within
the application itself, without listeners or a CORS proxy. The microcontroller
receives CBOR and requires no UI JSON compiler.

The other two modes are the target application's embedded MCP and an explicitly
configured external MCP proxy. They share the same SPLA HTTP MCP client. They
differ in target role and stored address, not in protocol or a second chat
engine. The application does not launch an external server and does not fall
back to it on a direct API failure.

Embedded MCP is an optional proof of concept on `NaWServer` inside the
executable. JSON-RPC requires a JSON parser; that cost is compiled out along
with MCP. Its presence does not imply support for JSON authoring operations:
the catalog advertises only actually implemented tools. For an MCU, the cost of
MCP may outweigh its benefit.

## Consequences

History, LLM orchestration, queueing, and tool execution belong to SPLA.
Palettes, bindings, pages, and persistence are executed by the existing device
services. Direct mode uses the shared codecs rather than a new C# or C++
JSON→CBOR implementation. The device address, embedded MCP address, and proxy
address are stored separately; model secrets remain in `SecureStorage`. This
iteration verifies Windows; S3 is not flashed.
