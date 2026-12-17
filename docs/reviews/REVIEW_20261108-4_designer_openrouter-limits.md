# OpenRouter: Real Connection and Free Provider Rate Limit

[Русский](REVIEW_20261108-4_designer_openrouter-limits.ru.md)

Verification on 2026-11-08 was performed from the running Windows demo via ordinary `DataRegistry`/CBOR commands. The key was neither extracted nor passed into test files.

`google/gemma-4-31b-it:free` returned HTTP 429. Exact provider diagnostic: `temporarily rate-limited upstream`, Google AI Studio, `limit_source=upstream_provider_shared_pool`. This is a shared free-pool rejection, not a lack of connection to OpenRouter and not a key error.

Diagnostics now extracts only the reason text from `error.metadata.raw` (plain text or JSON `error.message`), provider name, `limit_source`, and numeric `Retry-After`. Full metadata/body is not published, and the key is masked before truncating the message to the previous 512 UTF-8 bytes. Verified plaintext/JSON raw, redaction, ignoring remaining metadata, and `Retry-After`: assistant unit **24/24 PASS**.

For a working configuration, `nvidia/nemotron-3.5-super-vl:free` (supporting tools and images) was selected and saved. A real control request with a PNG of a red square passed through the same chunked CBOR upload → `HostAgent` → OpenRouter; the model replied `"Красный"` (Red). Free-only and `provider.max_price=0` remain enabled. Automatic switching to a paid model or hidden retries were not added. Availability of external free models changes; results belong to this acceptance run. Provider settings, key, and user project are not published.
