# Working Option: Bindings to Incoming Message Fields

[Русский](IDEA_20261020_data_event-message-bindings.ru.md)
Date: 2026-10-20.
Status: working development direction supported by the owner for further discussion. Not a final contract and not an implemented feature.

The continuation of this discussion is recorded in the [working model of the registry and bindings](../readme_bindings.md). It describes on-demand extraction, dependencies, persistent and screen subscriptions, the initial `--`, and returning to a screen. The direct binding example below remains an illustration of the original idea rather than a final structural choice.

## Purpose

The library's first standalone result is creating an LVGL tree and assigning properties and styles from a description instead of a large number of manual setter calls. Bindings are considered an additional mechanism on top of that loader; direct control of elements from code remains possible.

The proposed binding mechanism is standardized handling of messages from an application-provided stream or queue. The primary payload under consideration is CBOR; JSON is discussed as an alternative incoming data format. The queue itself is not expected to understand CBOR: the transport delivers the message, and an adapter and decoder provide it to the binding handler.

## Two Different Document Kinds

- An interface description defines the tree, styles, and binding rules; it is loaded when creating or replacing a screen.
- Data messages arrive when sources update; values for already-created elements are extracted from them.

Support for JSON messages does not automatically imply support for loading UI from JSON on the device. That is a separate question.

```text
Configured application queue / event stream
  -> delivery adapter (source, format, buffer, and length)
  -> CBOR decoder, or optional JSON decoder
  -> matching binding selection and field extraction
  -> formatting / consistent conversion
  -> object updates in the LVGL context
```

The common handler must use the same binding semantics for the supported subset of CBOR and JSON. Their types do not fully match; allowed types and conversions still need to be defined. An intermediate JSON/DOM tree and converting every CBOR packet to JSON are not mandatory.

## Named Application Registry

For an MCU, a fixed, bounded set of application-provided capabilities is considered. The registry can be a static table in firmware. Names are UTF-8 symbolic strings, without re-encoding into numeric IDs.

Possible entry kinds: readable current value, writable value or action, message source. Array data and the identity of a specific device inside a message do not necessarily require registering each element separately.

The application knows how to obtain data and perform actions; the screen description selects the source, field, and target. An incoming message does not require automatically creating a Subject per field or permanently keeping a full copy of all data in the library.

## Illustration, Not an Approved Schema

A `tpms` source message, shown in JSON for readability:

```json
{
  "sensor": "frontLeft",
  "pressure_Psi": 32.5,
  "temperature_C": 24.0,
  "battery": 87
}
```

Illustrative element description:

```json
{
  "type": "label",
  "id": "frontLeftPressure",
  "binding": {
    "source": "tpms",
    "where": { "sensor": "frontLeft" },
    "field": "pressure_Psi",
    "target": "text",
    "format": "%.1f psi"
  }
}
```

Meaning: from messages of the `tpms` source, select messages for the front-left sensor, extract `pressure_Psi`, format it, and update the text of the specified label. `source` denotes a logical source; a separate physical queue per source is not required. All key names and the example structure remain open for discussion; a universal filter/expression language has not yet been selected.

## Lifetime and Initial Value

A visual binding is scoped to the lifetime of its target element; source handling and writing values into the registry may be persistent and continue without that screen. An incoming message may be short-lived. Before deferred processing, buffer ownership must be ensured or extracted values must be copied. After applying the update, the message can be freed if nothing else depends on it.

Owner clarification: at power-on, before a value is received, `--` is displayed. When returning to a screen, a persistent subscription makes it possible to take the last known registry value; if processing was disabled and no current state is available, it must wait for a new event starting with `--`. Reading current application state is also possible. Staleness timeouts and the policy for hidden retained screens are still open. A cache or Subject are possible tools, not a mandatory part of every binding.

It must not be assumed that multiple receivers of a plain queue receive the same packet: broadcast delivery requires appropriate transport guarantees or a subscriber dispatcher.

## Open Questions

- Queue/stream adapter interface, subscribing, and removing subscriptions on screen unload.
- Types, nested paths, arrays, source identification, and simple selection conditions.
- Missing field, wrong type, unknown name, and corrupted message: explicit rules instead of silently substituting zero.
- Size and nesting limits, number of bindings, processing cost, and queue overflow policy.
- Update ordering, data ownership, and synchronization with the LVGL task.
- Formatting, allowed conversions, and the boundary with complex application logic.
- Reverse direction: writing values and invoking named actions on UI events.

## Basis in the Existing Experiment

In `../ESP32-BLETPMS-and-more`, source analysis on 2026-10-20 found:

- `src/modules/wifi/wifi.cpp`: building CBOR with `cbor` / `IP` fields and sending it to `CBOR_loop`.
- `src/modules/lcd/Network/lvgl_network.cpp`: receiving the packet, extracting `IP`, deferred label update.
- `src/modules/web/web.cpp`: another handler on the same stream forwarding CBOR to WebSocket.
- `src/modules/lcd/TPMS/lvgl_tpms.cpp`: receiving a typed TPMS event, locally creating CBOR, and manually mapping fields to two labels.

This is the original directional example, not a verified implementation of the new mechanism. No builds or hardware tests were run during the discussion; the neighboring project was not modified.
