# NaBrIks: Documentation, Reproducibility, and Transfer

[Русский](REVIEW_20261030-2_build_publication-and-licenses.ru.md)

**Subsequent owner decision:** all own code is MIT, while third-party code keeps its own terms. After the initial conservative review described below, the owner explicitly extended MIT to their former GPL code. Frontend/RGB LICENSE and metadata were aligned to MIT; historical GPL versions remain in Git. Added SPDX/copyright headers of the confirmed author (Oleg Kozhevnikov, 2026) to 329 maintained own files. Strict JSON, generated files, third-party icons, and LilyGO notices/adaptation were not relabeled. The exceptions registry in `LICENSES.md` contains the actual third-party areas. JS 311/311, MCP 8/8, and production build after headers — PASS. This is a separate licensing commit prior to C/C++ formatting, not a consequence of moving the repository.

After clarifying the RGB board chain, CC0-1.0 and `SPDX-FileCopyrightText: 2022 Espressif Systems (Shanghai) CO LTD` were additionally preserved for reset/init. `THIRD_PARTY_NOTICES.md` contains the exact pinned Waveshare file and full CC0; `board.cpp` is `MIT AND CC0-1.0`. This is not a return of the former GPL on own code.

Date: 2026-10-30. By the owner's instruction, NaCBORUIforLVGL history is preserved, and completed Windows responsive/Flex/ScreenViewport changes and documentation are included. History removal was assigned to another project, not this library.

## Preparation and Verification

- Root names were aligned to `Readme.md` / `Readme.ru.md` via intermediate Git renames. The English and Russian overviews are aligned: API, architecture, dependencies, clean checkout, limits, examples, and licenses.
- `examples/common` with Appearance/DemoData, public headers, and JS codecs are included in the source tree. They do not depend on local artifacts of the main application.
- Native CMake and `tools/test_native.ps1` accept explicit paths to LVGL/TinyCBOR; prepared S3 `managed_components` is no longer mandatory for host tests.
- Verified a clean export of the staged Git tree without SDK/sibling repositories/builds. `npm ci`, **311 JS tests**, `contract:check`, production build — PASS. Separate MCP install/tests — **8/8 PASS**.
- Native suite from the clean tree with official LVGL 9.6.0 and TinyCBOR 0.6.1 — PASS. Windows Release built with freshly downloaded official sources; regression, resize of all pages, and real CPU/RAM/two GPUs — PASS.
- Dependency tags verified via remote refs: LVGL `80ca777e37a2b176770726a02e07a6fb79ef0b39`, TinyCBOR `1e8296f94e40c6ac976d4c5a7b1db7f45978a83f`.

Clean checkout verification discovered an EOL difference between Git blobs and the working tree. Added `.gitattributes` with LF for text. Screen v3 preserves the historical fingerprint `88b890b59be1a2bc499022a2e23870779778bf58dff3430f0ef8f091ae9c557a` via explicit CRLF canonicalization when computing this published hash. A dedicated test checks LF/CRLF and sensitivity to other changes. Fingerprints/wire ABI numbers did not change; existing compiled projects are not invalidated.

## Licenses and Privacy

Core/codecs/MCP/common/Windows/LilyGO — MIT. Frontend/RGB initially kept existing GPL-3.0-only provenance; Tabler/LilyGO and other notices were preserved, OS fonts were not copied. The external server license applies to its selected revision and does not relicense adapted files here. Transfer and history do not remove notices. Voluntary donations do not change the license; no payment link was created.

In the initial snapshot, 530 text files were checked; after preparation — 534. Neither they nor the existing history had matches against checked GitHub/AWS/private-key secret patterns and known local addresses/identifiers. This is a check of specific patterns, not a universal guarantee. SDK, firmware, logs, photos, and private config remain ignored. All local Markdown targets were checked case-sensitively; links to unpublished local artifacts were replaced with explanations. 39 external Markdown URLs were checked; private GitHub resources are verified via authenticated API rather than unauthenticated HTTP 404. A historical link to the former server name was replaced with the current one.

The source GitHub repo was confirmed private before transfer; the current account has admin, and admin role in NaBrIks was confirmed. Transfer was performed via the GitHub transfer API: actual owner `NaBrIks`, `private=true`, `visibility=private`, default branch `master`. Canonical address — [NaBrIks/NaCBORUIforLVGL](https://github.com/NaBrIks/NaCBORUIforLVGL). Origin was updated; refs of the initial published commit `20a13fa` matched on the target server. Original `db04f1a` remains an ancestor; history was not rewritten. GitHub Contents API confirmed `Readme.md`, shared Appearance, and public `ProjectService` header in the remote tree. Final SHA is also verified by `git ls-remote` after committing corrected canonical links. Boards, their partitions, and shared FS were not changed in this task. No new hardware acceptance is claimed; original evidence and build outputs are in ignored `local/`.

## npm Notices Clarification

Actual `cborg` 6.1.3 (style/screen) and 4.5.8 (project) are Apache-2.0 (Rod Vagg, 2020); the old MIT entry in the sources registry was corrected. Full Apache terms and notices of cborg/Vue/Tabler are included in the production editor via `frontend/public/licenses`. These are third-party terms; MIT on own code does not replace them.
