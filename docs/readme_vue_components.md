# Embedding the Vue Style Editor

[Русский](readme_vue_components.ru.md)
`StyleSection.vue` is a standalone first-level section. `StyleGroup.vue` is a standalone second-level group. They do not depend on `App.vue`, HTTP/WS, `localStorage`, or the controller. Connectivity and auto-apply remain the responsibility of the hosting application.

`v-model` is a properties object, for example `{width:420,height:150}`. It does not include `scope`, style name, or other packet fields. The components emit a new object, preserve properties outside the edited block, and remove a property when cleared. The accepted naming format matches the codec.

```vue
<script setup>
import {ref} from 'vue';
import StyleSection from './components/StyleSection.vue';
import StyleGroup from './components/StyleGroup.vue';
import './design/themes.css';
import './design/editor.css';
import './design/ui-tooltip.css';
import './design/ui-tooltip.js';
import './number-wheel.js';
const properties=ref({width:420,height:150});
</script>

<template>
  <!-- All geometry -->
  <StyleSection section="geometry" v-model="properties" />

  <!-- Size only, without left bar or collapse -->
  <StyleGroup group="size" v-model="properties"
    :show-side="false" :collapsible="false" />

  <!-- Data only, with column headers hidden as well -->
  <StyleGroup group="size" v-model="properties"
    :show-side="false" :collapsible="false" :show-header="false" />
</template>
```

Import paths are shown relative to `frontend/src`; in another application they need to be adapted. Requires Vue, the `@lvgl-cbor/style-codec` package, and native CSS nesting support (as in the current Vite build).

Sections: `geometry`, `appearance`, `graphics`, `effects`, `layout`. Groups: `size`, `position`, `transform`, `padding`, `margin`, `background`, `border`, and the remaining IDs from `editor-schema.js`. Groups sharing a matrix (`padding`/`margin`, `border`/`outline`/`shadow`) are combined inside the section. To display one of those groups in isolation, pass `groups` with the desired subset of descriptors from `editorGroups`.

Frame props: `showSide` — left strip and corner cell; `collapsible` — collapse toggle button; `showHeader` — top strip. Everything is shown and expanded by default. When `showHeader=false` or `collapsible=false`, data remains accessible even if the block had previously been collapsed. Hiding the left side also hides the corner button.

The section accepts `query`, `group`, `onlyActive`, `resources`, as well as `groupShowSide` and `groupCollapsible` for nested groups. The host can react to `v-model` updates by sending CBOR. Waiting for a reply and coalescing subsequent changes remain in `App.vue`.

## Shared Input Rules and CSS

- `field-input.js` — unified validation for numbers, HEX colors, and bitflags. Empty clears the value; `0` is preserved. Incomplete or invalid numeric input is not sent as deletion.
- `StyleValue.vue` — shared type-driven editor. `OptionalStyleValue.vue` — compatible thin wrapper with `nullable=true`. Quick fields keep the previous required mode, while matrices allow clearing.
- `CornerFrame.vue` — shared 2×2 Grid frame, level colors, and collapse handling.
- `design/editor.css` — nested CSS for the editor only; `design/shell.css` — application shell. `style.css` aggregates imports.
- `--editor-number-width`, `--editor-control-height`, `--editor-row-height`, `--editor-side-width`, `--editor-label-width` — shared dimension tokens. Level colors are in `design/themes.css`.

For isolated embedding, the site shell and its menu are not needed. Font/base input styles are applied by the editor via the `style-controls` class; the host can override tokens on its container.

## Screen and Preview

`VirtualScreen.vue` accepts `screen`, `width`, `height`, `grid` (`0` off), `zoom` (`0` auto, otherwise percent), and `selected`. It emits `select` with the node ID. `ResizeObserver` and scaling belong to the component; network and `localStorage` belong to the host.

`PreviewPanel.vue` adds resolution/zoom/grid controls. `PreviewNode.vue` recursively renders the tree through the pure `preview-style.js` transformation. `ScreenEditor.vue` edits the document and node selection; persistence of the screen list lives in `state/screen-workspace.js`.

`DeviceTasks.vue` is independent of shell state: it receives `tasks`, `online`, `language` (`ru`/`en`). It sorts rows itself and does not poll the device.

`StyleSection` additionally accepts `excludeGroups` and `excludeFields` so the host can substitute dedicated editors for dimensions/arrays without copying whole sections.

`ScreenEditor` arranges the tree and properties in separate full-height columns with independent scrolling and a tree-width splitter. `ScreenNodeProperties` formats widget data, flags, geometry, and layout using shared `CornerFrame`s. `StyleSection` provides the `before-groups` slot for dimensions with `%`/`content` and specialized layout editors.

`ScreenDimensionValue` accepts pixels, percentages, and `content`. The numeric part is adjusted via shared `number-wheel.js` handling: step `1`, `Shift` — `10`. `%` is preserved; incomplete input and `content` are not overwritten by the scroll wheel. Text for built-in samples and newly created widgets is Latin, without expanding firmware fonts.

`PreviewActions` is a shared toolbar for apply, auto-apply, and validation. It mounts in the `PreviewPanel.actions` slot and knows nothing about HTTP/CBOR or document kind. Style auto-apply keeps its previous setting; screens have a separate setting, initially off. New edits made while a packet is in flight are coalesced and sent after ACK.

`component-preview-link.js` coordinates creating the selected widget kind on the MCU via `/component-ws` and subsequently applying the named style. One instance is created at a time; pending changes pick up the latest selected kind/text/size. Sample kind and text are saved together with preview settings.
