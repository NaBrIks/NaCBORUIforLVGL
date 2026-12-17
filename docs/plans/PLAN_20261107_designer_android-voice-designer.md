# Android: Voice Designer and LVGL Player

[Русский](PLAN_20261107_designer_android-voice-designer.ru.md)

Date: 2026-11-07. Status: **closed** (the MAUI Blazor Hybrid Designer for Windows/Android was extracted into the standalone [NaCBORUIDesigner](https://github.com/NaBrIks/NaCBORUIDesigner) repository; the original direction for voice input and offline LVGL on Android is preserved historically).

## Primary Scenario

The user speaks into a microphone to describe the desired interface. The application
keeps an editable request text, obtains a project description from the selected
model, validates it with the shared codecs, and renders the result on real LVGL
right on the phone. Refining by voice or text updates the same project. A small
editor for manual adjustments to sizes, labels, and styling is a secondary
capability, not the primary way of assembling a screen.

The phone can also open an existing JSON/CBOR project. Connecting to an MCU
lets it fetch its actual capabilities and data, preview the new interface,
and save it separately. Authoring an interface does not require adding a model to
MCU firmware.

## Single Format, Codecs, and Engine

```text
Voice -> recognized text -> editable prompt
                                  |
Actual MCU catalog ---------------+--> selected model -> Project JSON
Current project & edit history ---+                           |
                                                      shared validation
                                                              |
                              shared JSON <-> CBOR codecs -> Project CBOR
                                                              |
                       shared ProjectService / ScreenRuntime / DataRegistry
                                                              |
                                                  real LVGL on Android
                                                              |
                                  existing MCU API: preview / show / save
```

The foundation is the existing C++ runtime, bindings, events, and project format;
see [Windows player](../readme_windows_player.md). A separate Android JSON executor,
custom binding model, or parallel parsers are not planned.
The model outputs an editable project rather than arbitrary executable code.

The Windows Win32 backend cannot be ported to Android unchanged. Android needs
its own display/input, application lifecycle, time, file/resource, and
platform-shell bridge adapters. Building/linking the shared core via NDK and
bridging with the shell is a prototype candidate, not an already chosen
implementation. Rotation, pixel density, touch input, app pause/resume, and
LVGL thread ownership must be verified separately. Windows fonts are not carried over.

The existing shared codecs are written in JavaScript. The prototype must select a
way to package/execute them on Android and bridge CBOR transfer to C++: for example,
an isolated JS context or a platform with a suitable JS host. The specific host,
library, and dependency footprint have not yet been chosen. The presence of Node.js
in the Windows demo does not make it mandatory on a phone. Platform file adapters
must be kept separate from shared compilation; writing a second codec in Kotlin/C++
for Android is not proposed.

## Catalog for the Agent

The model must design against available capabilities rather than guessing them by
name. The source of truth is application/MCU metadata and shared contracts:

- permitted components, their methods, states, styles, Flex/Grid, and constraints;
- actual resources: font/image names and types, display dimensions;
- data sources and actions: stable names, titles/descriptions, types,
  nested fields, writability, units, and limits;
- navigation methods, nested pages, and instance retention policies;
- for time series — series shape, period/time, gaps, and storage limit
  once formalized in the shared registry.

The required registry description must come from a single shared API/MCP catalog
rather than being maintained as a separate Android-only list. Proposed metadata
extensions and dynamic lifecycle are agreed in the shared registry first.
Current capabilities and boundaries are described in [bindings](../readme_bindings.md)
and [MCP](../readme_mcp.md).

For small models, do not send all contracts, documentation, and current
values in full with every request. Provide a compact group overview followed by
targeted requests for needed components/data branches and exact descriptions of
selected methods. Filtering changes the model's context size; final validation always
uses the full matching catalog. The number of description-fetch steps,
the size of each response, and the overall request budget are bounded.

Current [Designer modes](https://github.com/NaBrIks/NaCBORUIDesigner#target-connection-modes) use
the direct API as the primary path. MCP profiles use the SPLA HTTP client.

## Providers and Voice

OpenRouter is the requested connection candidate, not the sole transport.
The provider boundary must allow swapping the model and service, connecting another
compatible endpoint, or using a locally running model without rewriting the project,
renderer, or codecs. Compatibility of the API, structured output, tool calling,
streaming, timeout, and cancellation is verified for the chosen endpoint;
an identical URL format does not prove identical model behavior.

Speech recognition is a separate swappable capability. Investigate Android's system
recognizer, a server-based option, and—on suitable devices—a local option.
Text input remains available when no microphone or speech recognition is present.
The user can edit the recognized text before submitting and continue
via text. Spoken TTS responses are not required for the first deliverable.

Running a model directly on the phone is a separate investigation covering RAM,
speed, thermals, battery, model size, and generation quality with the catalog.
Do not promise an arbitrary LLM on a low-end phone. When local inference is
unsuitable, the same workflow uses an external endpoint. Provider keys are not
stored in the JSON/CBOR project, capabilities snapshot, or conversation history;
their secure storage mechanism is chosen together with the Android host.

## Validation, Preview, and MCU

1. Fetch the target application/MCU catalog and save its exact snapshot along with
   contract versions. An offline snapshot is explicitly distinguished from verified
   current device capabilities.
2. Pass the prompt, current project, and required catalog parts to the model.
3. Validate the resulting Project JSON with the shared validators: methods, resources,
   binding/action types, page references, and limits. Errors feed back into a bounded
   repair loop; an invalid project is never applied.
4. Compile CBOR and render on the phone via the shared runtime. If Android
   lacks an MCU native component or resource, that is explicitly an incomplete preview;
   do not pass off a similar placeholder as an exact reproduction of the component.
5. Before sending to the MCU, verify the current catalog/contracts and revalidate
   the project if capabilities changed. Execute the existing `preview`, then
   inspect ACK, project/composition state, bindings, and errors.
6. Perform persistent storage with a separate command via the existing `save`
   with `revision` check. Preview and opening a project do not save on their own.
   A conflict is never overwritten by an automatic retry.

Switching pages, testing the model, and connecting the phone must not implicitly switch
the MCU display. Display and storage preserve the already accepted separate operations.
Native components can be modified via the description only within their exposed
parameters/methods; arbitrary replacement of their C++ drawing via CBOR is not promised.

## History and Reproducibility

Store the editable prompt and refinement text, selected provider/model,
accepted Project JSON, corresponding CBOR, and exact capabilities snapshot
against which the result was verified. Draft model responses and the accepted project
are distinct. Each subsequent edit builds on a specific project state;
undo/redo and session resume must not silently substitute the baseline
version. Voice recordings, if retained, have a separate retention policy;
long-term audio storage is not a requirement of the primary scenario.

Intermediate sample data for preview is separated from actual MCU measurements.
Conversation history serves as editable context rather than a replacement for the
saved document and its version. Old messages are not sent unboundedly:
when trimming context, the exact current project and catalog remain accessible.

## Resources and Optional Features

Pre-bound project/CBOR size, node and instance counts, Android resource/buffer
budgets, update queues, and local history volume.
For the provider, separately bound context size, response size, concurrent requests,
tool-call steps, repair attempts, and timeout. Cancellation frees requests and
temporary buffers; replies from an old job never replace a newer project.
Actual budgets are selected after measurements on the target phone.

Voice, external providers, a local model, MCU connection, and the small editor
must be independently toggleable. Standalone opening/viewing of JSON/CBOR
requires no working model, microphone, MCU, or provider service.
Chart history belongs to the data source and is bounded; recreating the
phone UI does not trigger unbounded re-accumulation.

## Implementation Sequence

- [ ] Android prototype: real LVGL, shared C++ runtime, and real shared
      JSON/CBOR codecs in the chosen host. Open the same project and verify
      layout, styles, bindings, events, and nested pages. Measure app size,
      memory, and latencies; separately test background/resume/rotation.
- [ ] Pluggable providers and voice: start with text input and one endpoint
      candidate, then add provider switching and speech recognition. Verify the
      bounded validator-repair loop and accepted-project history.
      Evaluate the local/on-device option separately without committing to ship it.
- [ ] Integrated MCU workflow: real catalogs, group-based description fetching,
      phone/MCU compatibility verification, preview, diagnostics, and separate save.
      Verify revision conflict, catalog change, and network loss without duplicate commands.
- [ ] After the core voice scenario: minimal manual edits and improved
      history navigation. Further editor expansion only as actually needed.

Completion criterion for the first end-to-end scenario: the user formulated a request
by voice, corrected the text if necessary, obtained a validated project,
saw it on LVGL on the phone, and could separately display it on the MCU without
implicit saving. Confirming persistent storage is the next explicit outcome,
not a side effect of a successful preview.

This plan adds no dependencies, service registrations, network requests,
provider keys, Android code, or firmware changes. The listed integration options
remain to be verified in separate tasks.

## Windows as the First Verification Testbench

Prior to the Android port, test description and data scenarios on the existing real
LVGL under Windows. One JSON/CBOR project, the shared codecs/core, and the code-based
demo data generator allow testing bindings, events, data loss/recovery,
nesting, history, and the grouped catalog without attaching a board. This is the primary
low-cost validation loop for the idea. Android then adds its display/input adapter,
voice, and chosen shell; S3 separately verifies hardware integration and resources.

On 2026-11-07, one project created from scratch was already verified on S3 via MCP and on Windows
as JSON and CBOR: `demo.speed` readings from the code generator, label binding, and
navigation between child pages. That is verification of the existing shared runtime,
not implementation of the planned Android support, models, or new catalog.

## Status as of 2026-11-08

The first MAUI Blazor Hybrid version for Windows/Android was implemented separately:
[guide](https://github.com/NaBrIks/NaCBORUIDesigner). SPLA handles history, the model, and MCP;
a small UI displays chat, attachments, and the actual target frame.
This version does not implement voice, a local offline LVGL renderer on the phone, or
native HTTP MCP in firmware. Those items from the original plan remain open.
