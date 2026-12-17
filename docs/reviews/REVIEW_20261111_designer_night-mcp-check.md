# Night and External MCP Check for Designer

[Русский](REVIEW_20261111_designer_night-mcp-check.ru.md)
On the 7-inch example, Designer saved eight `Night` roles and modified a button's styling. Upon re-reading from persistent storage, those eight roles contained exactly the three specified colors. The displayed revision matched the saved one, and the active scheme was `Night`.

The constraint of limiting the entire interface to three colors remained unmet:

- Four local amber labels on `Dashboard`, `Radar`, and `Trip` remained in the project. The model confirmed that it skipped that step. A conditional binding or theme role would have allowed changing them from JSON while preserving the other schemes.
- Native speedometer, signal indicator, and radar draw several colors from C++. Their registered methods control data, while internal colors are not part of the device capabilities. Theme styles or parameterizable component properties are needed if the palette is to apply to them as well.
- The model modified local colors of the `Night` button, so that color applies to it under other schemes too. It did not verify the final frames of `Setup` and the other schemes.

During saving, some HTTP responses dropped with `ResponseEnded` or a timeout. After the drops, revisions continued to advance and documents read back from storage. From the log, the cause of connection closure at the TCP or device level was not established. Single-document editing bounds the size of model arguments, but the existing `ProjectClient` sends the entire CBOR project. Loss of the reply on `finish` is now handled by the shared client: it re-reads the saved project and confirms only a matching candidate. Without confirmation, the tool reports `unconfirmed` and the observed revision if one could be obtained. The save command is not automatically retried.

To compare agents, use the same initial project, the same user prompt, and the same tool catalog. An external agent begins with `get_authoring_instructions` and receives the same English system text as Designer. Separately recorded are model argument errors, transport errors, availability of needed capabilities, saved project contents, and the final frame.

Windows acceptance. A single running Designer instance served an external client over Streamable HTTP, protocol `2025-11-25`. The client received 23 tools, the full English prompt version `2026-11-11.2`, style from the live S3, and PNG with frame metadata. Missing argument and stale revision are returned as an MCP tool error. Standard HTTP connection reuse was verified. The S3 project was not modified during the external client check. Write and restart on a temporary Windows project were verified through Designer's shared toolset. Antigravity itself was not launched.
