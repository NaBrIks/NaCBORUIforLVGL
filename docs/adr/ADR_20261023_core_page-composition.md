# ADR: Nested Page Instances

[Русский](ADR_20261023_core_page-composition.ru.md)
Status: accepted by the owner on 2026-10-23.

## Decision

A page remains a single description of UI, bindings, and events. It can be loaded standalone or instantiated inside a regular node of another page. There are no "shell" or "child page" types in the portable contract. Instances form an ownership tree; project descriptions form a graph of permitted insertions.

A node with `view` declares permitted pages, an initial page, a retention policy for each page, and a sizing mode. A `navigate` event selects a page of a local container. Page, node, and source names remain symbolic in the document. Executable transitions are resolved once into local indices; an instance receives a numeric identifier.

`ScreenRuntime` owns child `ScreenRuntime` instances, reusing the same screen v3 cursor executor, the shared `StyleService`, and the application-owned `DataRegistry`. There is no separate screen interpreter. Additional composition metadata is versioned independently of screen v3 commands; older documents without composition retain their representation.

Policies: **Release**, **Cache**, **Retain**. Creation is always on demand. Inactive instances pause bindings, events, and activation-aware native components. Returning applies the source's latest snapshot. Measurement history and hardware operation are controlled by the application, not by whether a page is on display.

Child instances terminate before parent objects are deleted. Simple global limits bound depth, instance count, and the inactive cache. Retained pages are not evicted; when a limit is exhausted, navigation displays an error. There is no automatic free-heap memory management.

On error, the selected tab stays selected and the content is replaced by a red cross. An explicit project load or preview rebuilds the entire composition. Saving the project still does not switch the current screen. A revision-keyed cache is not introduced.

Sizing: container fill or the page's declared design size. Scrolling is controlled by ordinary LVGL properties. The editor shows nested preview within the specified viewport and a relation graph derived from the same descriptions; there is no separate copy of the graph in the project.

## Application

The NTP time/IP bar and bottom navigation are an ordinary example page. The `system.clock` and `system.network` sources belong to the ESP-IDF application, not the UI core. The general-purpose editor contains no special forms or branches for this shell.

## Consequences

- Reusing a page does not require globally unique names for its objects.
- A continuous chart requires bounded history in the source; pausing the UI does not recover missed measurements by itself.
- Retention preserves widget state at the cost of memory; preserving application state across deletions remains the application's responsibility.
- Browser preview checks layout and transitions approximately; hardware execution and acceptance are verified separately.

Implementation and examples: [guide](../readme_page_composition.md). This record captures the decision, not test results.
