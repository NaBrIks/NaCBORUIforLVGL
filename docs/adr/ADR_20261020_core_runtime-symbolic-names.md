# ADR: Runtime Screens and Symbolic Names

[Русский](ADR_20261020_core_runtime-symbolic-names.ru.md)
Date: 2026-10-20.
Status: accepted with respect to the direction explicitly set by the owner.

## Context

New LVGL screens need to be loaded without reflashing, and UI elements must be bound to application data. The project is located at `../lvgl-cbor`.

## Decision

The description is transmitted in CBOR. Field and entity names remain symbolic UTF-8 strings. Numeric key codes and name dictionaries are not introduced. LVGL object creation is performed by a dedicated executor. The project name is lvgl-cbor.

## Consequences

The description schema and binding contract must be documented separately. A new description composes the available firmware capabilities. This ADR does not select library versions, project license, API language, or a specific delivery mechanism.
