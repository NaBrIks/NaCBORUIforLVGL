# NaCBORUIforLVGL Documentation Layout

> **Authoritative (`STOP`):** If a change modifies behavior, contracts, or naming governed by this file, update the matching `agents/` specification in the same work before finishing.

NaCBORUIforLVGL follows the **NaBrIks Documentation & ADR Standard** (separating documents by **lifespan / genre** rather than topic) with mandatory bilingual pairing (`.md` for English, `.ru.md` for Russian with identical stems) across `docs/`.

The reasoning behind this layout lives in [`ADR_20261217_docs_genres-and-naming`](../docs/adr/ADR_20261217_docs_genres-and-naming.md).

## Folders and genres

| Path | Prefix | Language | Contents | Lifecycle |
|---|---|---|---|---|
| `agents/` | — | **English only** | Agent-facing rules: current architecture, UI constraints, C/C++ formatting, documentation rules | Must match current code; a mismatch is a bug |
| `docs/adr/` | `ADR_` | `.md` (EN) + `.ru.md` (RU) | Architectural decisions: context, decision, consequences, rejected alternatives | **Never edited** once accepted (except `Superseded by` pointer) |
| `docs/plans/` | `PLAN_` | `.md` (EN) + `.ru.md` (RU) | Active or historical work plans with an explicit status (`in progress` / `closed`) | Edited while active, marked `closed` when done |
| `docs/ideas/` | `IDEA_` | `.md` (EN) + `.ru.md` (RU) | Early proposals and exploration notes | Become a `PLAN_` / `ADR_` or are retired |
| `docs/reviews/` | `REVIEW_` | `.md` (EN) + `.ru.md` (RU) | Point-in-time code audits and hardware/host verification snapshots | **Never edited** once recorded |
| `docs/` | `readme_` | `.md` (EN) + `.ru.md` (RU) | Living user- and developer-facing guides (`docs/README.md` / `docs/README.ru.md` index) | Edited to stay accurate |
| `packages/authoring-prompts/` | `assistant-` | `.md` (EN) + `.ru.md` (RU) | Model-facing authoring system prompt and JSON method/enum references embedded in `NaCBORUI.Codecs` | Edited alongside codecs; validated by `tools/assistant_reference.mjs` |

Generated API references (`docs/style_matrix_lvgl_*.{html,data.json}`, `docs/widget_api_lvgl_*.{html,data.json}`) and SeMaps model files (`docs/diagrams/`) remain in `docs/` as tool-managed artifacts.

## File naming format

Dated records (`docs/adr/`, `docs/plans/`, `docs/ideas/`, `docs/reviews/`) use:

```text
GENRE_YYYYMMDD_<zone>_<short-name>.md
GENRE_YYYYMMDD_<zone>_<short-name>.ru.md
```

- **Same-day collision suffix (`YYYYMMDD-2`, `YYYYMMDD-3`, ...):** Add `-2`, `-3`, ... **only when `(genre, YYYYMMDD, zone)` collides**. Always check the next free slot across **`git log --all`**, not only the current branch, so parallel branches do not collide.
- **`<short-name>`:** Two to four lowercase hyphenated words (no underscores).
- **Never use the word `DESIGN`** in filenames or document genres — separate *why* (`ADR_`), *how it works now* (`agents/`, `readme_`), and *what we will do* (`PLAN_`).
- **History preservation:** Always rename or move tracked documentation via `git mv`.

## Closed `zone` list

Derived from `NaCBORUIforLVGL` subsystems and historical boundaries:

| Zone | Scope |
|---|---|
| `core` | Portable C++ runtime & services (`src/`, `include/lvgl_cbor/`): `ScreenRuntime`, `StyleRuntime`, `StyleService`, `WidgetRegistry`, `ProjectService`, `ProjectStore`, `CatalogProjectStore`, `capabilities`, `layout_debug`, display viewport, page composition |
| `contracts` | Versioned wire ABIs, opcodes, lock files, and JSON schemas (`contracts/`: `style-api-v2`, `screen-api-v3`, `binding-api-v1`, `composition-api-v1`, `presentation-api-v1`) |
| `data` | `DataRegistry`, `DataCatalog`, `DataHistory`, data bindings, deferred events, `FormatRegistry`, and CBOR presentation programs |
| `codecs` | Shared JS/TS packages (`packages/*`), authoring prompts (`packages/authoring-prompts/`), `browser-tools`, and `.NET` wrapper (`dotnet/NaCBORUI.Codecs`) |
| `web` | Vue 3 web editor, CSS layout preview, modular editor panels, and `NativeViewer` (`frontend/`) |
| `network` | `integrations/nawserver/`, HTTP/WS APIs, LVF1/LVF2 display transport, remote pointer input, and optional native embedded MCP |
| `examples` | Hardware and desktop demos (`examples/s3_style_lab`, `examples/lilygo_t_display_s3`, `examples/windows_player`, `examples/memory_bench`, `examples/native_widget`, `examples/common`) |
| `designer` | Historical pre-extraction MAUI Designer & AI authoring records (`tools/designer` prior to extraction to `NaCBORUIDesigner`) |
| `build` | Build/deploy/contract/formatting tooling (`tools/`, `CMakeLists.txt`, `library.json`, `PackNuGet.ps1`, Uncrustify, licensing, repository publication) |
| `docs` | Documentation layout, bilingual conventions, project naming, and SeMaps architecture diagrams (`docs/`) |

A new zone is added only by updating this rule and the documentation ADR, never ad hoc.

## Rules that matter

1. **Never edit an accepted `ADR_` or a `REVIEW_`.** If a decision changes, create a new `ADR_` that supersedes the old one and add a single status pointer line in the old file (`Superseded by ADR_...`).
2. **Status lines** belong only in `ADR_` (`accepted` / `superseded by ...`) and `PLAN_` (`in progress` / `closed`).
3. **Keep `agents/` synchronized with code:** If a code change alters behavior, contracts, UI standards, or build/release rules governed by `agents/*.md`, update the matching `agents/` file in the **same change**.
4. **Bilingual `.md` / `.ru.md` pairing (`docs/`):**
   - English uses `<stem>.md`; Russian uses `<stem>.ru.md` with the **exact same base filename stem**.
   - Place mutual language cross-links (`English` / Russian) at the top of both files.
   - Update both language versions synchronously when adding or editing `docs/` documents and verify all relative links (including generated `readme_style_indices.{md,ru.md}` via `npm run contract`).
5. **Agent rules stay English-only (`agents/`):** `agents/*.md` enters LLM prompts directly, so keep `agents/` strictly in English. Human-facing Russian guides belong in `docs/readme_<topic>.ru.md` paired with `docs/readme_<topic>.md`.
6. **Public repository hygiene:** Never commit personal local filesystem paths, real device hardware IDs, LAN topology, or credentials in documentation, fixtures, or examples.
