# ADR_20261217_docs: Documentation Genres, Naming, and Bilingual Rules

[Русский](ADR_20261217_docs_genres-and-naming.ru.md)

Status: **accepted**

In the context of `NaCBORUIforLVGL` accumulating historical ADRs without subsystem zones, single-language Russian-named `.md` files across `docs/adr/`, `docs/plans/`, `docs/ideas/`, `docs/reviews/`, and `docs/readme_*.ru.md`, plus stale `tools/designer` references after extracting `NaCBORUIDesigner`, we decided to adopt the **NaBrIks Documentation & ADR Standard** (`agents/documentation.md`), unifying all documents under explicit genres, a closed 10-zone vocabulary, strict `.md` / `.ru.md` bilingual pairing, English-only `agents/`, and updated cross-links.

## Context

Earlier development in `NaCBORUIforLVGL` produced rich technical documentation, but its layout drifted across iterations:
- Early ADRs used `lvgl-cbor` as a temporary prefix while later ADRs, plans, ideas, and 64 reviews omitted `<zone>` altogether.
- Most ADRs, plans, ideas, and reviews were written in Russian under plain `.md` filenames without English counterparts, while most `docs/readme_*.ru.md` guides lacked `.md` English pairs and `docs/README.md` was Russian-only.
- `agents/` contained a Russian file (`agents/code_style.ru.md`), `docs/ui-principles.md` sat outside `readme_*` naming, and several unaccepted proposals resided in `docs/plans/`.
- Extracting the MAUI Designer into `NaCBORUIDesigner` left `tools/designer/` links broken and Designer-only guides inside `NaCBORUIforLVGL`.

## Decision

1. **Separate documentation by lifespan (genre) in both folder and prefix (`agents/documentation.md`):**
   - `agents/*.md` — authoritative English-only rules synchronized with the current codebase (`architecture.md`, `code_style.md`, `ui-principles.md`, `documentation.md`).
   - `docs/adr/ADR_YYYYMMDD[-N]_<zone>_<short-name>(.ru).md` — **immutable** Architecture Decision Records (`accepted` / `superseded by ...`).
   - `docs/plans/PLAN_YYYYMMDD[-N]_<zone>_<short-name>(.ru).md` — mutable work plans with explicit status (`in progress` / `closed`).
   - `docs/ideas/IDEA_YYYYMMDD[-N]_<zone>_<short-name>(.ru).md` — unaccepted proposals and exploration notes.
   - `docs/reviews/REVIEW_YYYYMMDD[-N]_<zone>_<short-name>(.ru).md` — **immutable** point-in-time audits and verification reports.
   - `docs/readme_<topic>(.ru).md` — living user and developer guides indexed in `docs/README(.ru).md` (including generated `readme_style_indices.{md,ru.md}` validated by `tools/style_contract.mjs`).
2. **Closed 10-`<zone>` vocabulary:** `core`, `contracts`, `data`, `codecs`, `web`, `network`, `examples`, `designer`, `build`, `docs`.
3. **Collision rule (`-2`, `-3`, ...):** Append `-2`, `-3`, ... to `YYYYMMDD` only when `(genre, YYYYMMDD, zone)` collides, checking across `git log --all`.
4. **Bilingual pairing in `docs/`:** Every human-facing document in `docs/` (`README`, `readme_*`, `ADR_`, `PLAN_`, `IDEA_`, `REVIEW_`) carries both `<stem>.md` (English) and `<stem>.ru.md` (Russian) with mutual language links at the top.
5. **Migration & extraction cleanup:**
   - Preserve Git history for all renamed/moved files via `git mv`, placing Russian originals under `.ru.md` and adding full `.md`/`.ru.md` pairs.
   - Move `agents/code_style.ru.md` to `docs/readme_code_style.ru.md` (+ `.md`) and `docs/ui-principles.md` to `docs/readme_ui_principles.ru.md` (+ `.md` + `agents/ui-principles.md`).
   - Move unaccepted proposals (`image-resources`, `layout-debug-readability`, `layout-inspection`) from `docs/plans/` to `docs/ideas/`, and close completed/extracted plans.
   - Remove extracted Designer-only living guides (`readme_maui_designer`, `readme_designer_connections`, `readme_designer_storage`) and point all remaining Designer links to the external `NaCBORUIDesigner` repository (and moved prompts to `packages/authoring-prompts/`).
   - Remove personal workstation feed paths from `AGENTS.md` (while leaving `PackNuGet.ps1` build script unchanged).

## Consequences

- Every document's role, date, subsystem zone, and mutability are clear from its path and filename.
- All living guides, plans, ideas, ADRs, and historical verification reports are accessible in both English and Russian with working relative links.
- Authors and agents must maintain bilingual `.md` / `.ru.md` pairs under `docs/`, update `agents/` alongside code changes, and check `git log --all` before choosing same-day zone filenames.

## Rejected Alternatives

- **Keep Russian-only docs under `.md` without `<zone>`:** Rejected because it violates the organization standard, breaks language discovery, and obscures subsystem ownership.
- **Keep Designer-only living guides inside `NaCBORUIforLVGL`:** Rejected because `tools/designer` was extracted into `NaCBORUIDesigner`; keeping parallel guides causes drift and broken relative links.
- **Retain `agents/code_style.ru.md` inside `agents/`:** Rejected because `agents/` enters LLM context directly and must remain English-only.
