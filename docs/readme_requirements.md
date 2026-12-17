# Requirements

[Русский](readme_requirements.ru.md)

Basis: owner discussions on 2026-10-20 and 2026-10-21.

## Confirmed direction

- Project name: **NaCBORUIforLVGL**. Repository name: `NaCBORUIforLVGL`; local folder name is arbitrary.
- Load completely new screens at device runtime without reflashing.
- Support binding UI elements to application data.
- Reduce manual property/style wiring and support dynamic design switching; basic bindings remain an essential part of the direction.
- Provide persistent bindings that keep processing across screen changes alongside screen-scoped bindings that tear down.
- Display `--` on startup before a value arrives rather than substituting zero.
- Transmit descriptions in CBOR using UTF-8 symbolic names for entities and application data. Under the 2026-10-21 refinement, numeric instructions with versioned indexing are permitted for style methods.
- A dedicated executor translates descriptions into LVGL objects; the CBOR decoder does not replace this executor.
- The current stage covers a shared style service, dynamic screens/components, bidirectional codecs, an S3 web test bench, and the data/events implementation authorized by the owner on 2026-10-22. Editor capabilities adapt to firmware metadata.

## Options under discussion

For the initial experiment: JSON as the authoring source, a separate reusable JS codec, TinyCBOR on ESP32-S3, LVGL 9.6.0, and the style ABI v1 contract. A universal screen document schema is not yet finalized.

[Binding model](readme_bindings.md): fixed named registry of typed sources/actions, domain event handler, bounded expressions, and notification of dependent bindings. A full scripting language is not used; the adopted expression contract sets the boundaries of the first version.

## Needs definition

Document schema and version; widgets and styles; binding data types and formatting; actions; resources; limits; memory ownership; error handling; screen replacement and unloading; supported platforms; license for authored code.

## Owner clarifications 2026-10-22

The goal is a **general-purpose editor** suited to diverse applications and components. Radar, speedometer, and other examples must not dictate its interface. Dedicated buttons, custom forms, name/ID branches, and privileged placement for any specific custom component are prohibited. Type lists, labels, method IDs, argument shapes, and initial dimensions come from the board's catalog and run through shared mechanisms. Adding a native component with supported argument shapes requires only registration and metadata, without editing the editor. When a new argument shape is needed, extend the shared schema and field mechanism. Demo component implementations and fixtures remain in separate disableable example modules.

Code must stay maximally modular. Shared validation and transformation rules must not be duplicated. `App.vue` owns view composition and component assembly. Removing duplication while preserving behavior is encouraged.

Static global, dynamic global, screen-scoped, and object-local styles are served by a shared service. When a screen is destroyed, resources are freed after its objects; caching is optional. Memory profiling and automatic eviction policies are deferred for now.

Owner proposals are evaluated first by pros, cons, suitability, and maturity. A proposed mechanism is not treated as a strict mandatory directive when the owner frames it as an option.
