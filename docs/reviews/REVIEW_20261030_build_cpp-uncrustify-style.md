# Unified C/C++ Formatting: Uncrustify

[Русский](REVIEW_20261030_build_cpp-uncrustify-style.ru.md)

Date: 2026-10-30. Direct owner decision: NaWServer profile, Uncrustify **0.83.0_f**, own maintained C/C++ files. Formatting was separated into its own commit after functional and license changes. Behavior, dependencies, and wire ABI numbers were not changed.

## Profile and Scope

- Root `uncrustify.cfg` preserves the NaWServer profile. SHA256 of the published Git blob with LF:
  `3be39942f18335d9a89956cc2c710de872f3372db5b3c8e172f4c66c8cc2a457`.
  SHA256 of the checked working copy with CRLF:
  `5002ec0eef0aab6e8ca441655ea4e30da2f9469b552b75d6a10ab53400ab8f21`.
  The difference concerns line endings only; the profile settings are identical.
- Adapted the [English](../../agents/code_style.md) and [documentation](../readme_code_style.md) style guides; commands match the actual `tools/format_cpp.ps1`, with no machine paths in Git.
- The list is built from existing Git-tracked files: **93 files**, of which **87 were modified**. Check/Apply/List modes and an explicit formatter path are supported.
- Excluded at any depth: `vendor/third_party/managed_components/node_modules/.pio/fonts/generated/SIG`, contracts/generator catalogs, `assets.hpp`, `sample_image.hpp`, and the third-party LilyGO `board.cpp` adaptation. Vue/JS/JSON and third-party libraries were not formatted. SPDX/CC0 and verified notices were preserved.
- The former `.clang-format` is inactive; the local archival copy is ignored.

## Verification

Two Apply passes converged to Check with no differences. A third Apply was checked by SHA256 on each of the 93 files: **0 changes**, Check: **0 errors**. Local comparison of C++ tokens across the 87 modified files found no differences after excluding comments, whitespace, and equivalent splitting of closing `>>` on nested templates. This is an auxiliary check; builds and regression scenarios are verified separately.

After formatting, the following passed:

- full native suite with official LVGL 9.6.0 / TinyCBOR 0.6.1;
- Windows Release with the same official dependencies;
- hidden Windows regression: 12 standard types, four schemes, events, writeback, JSON/CBOR, invalid loads, nesting, and shutdown;
- real Win32 resize: five sizes, all four pages, bounds of every component, no clipping/extra scroll, persistent instance and history;
- real CPU (32 logical processors), RAM, and two GPUs: accumulation of 32 samples off-page, CBOR input, schemes, and bounds. Inspected LVGL snapshots of System 800×480 and 1600×900 with separate Flex blocks for CPU/RAM/GPU/GPU memory;
- JS **311/311**, MCP **8/8**, `contract:check`, editor production build;
- zero broken local Markdown targets and zero matches of checked secret/local-identifier patterns in the tree and history. The latter is a check of specific patterns, not a universal guarantee.

Boards, their firmware, partitions, and files were not touched. The owner's visible application was not restarted; checks use hidden Windows instances without input.

## Identical CMD Commands for Owner Projects

Added root `uncrustify-check.cmd` and `uncrustify-apply.cmd` as thin wrappers over the existing `tools/format_cpp.ps1`. The file list, all UI-specific exclusions, and the pinned version remain in a single helper; traversal logic is not duplicated. Apply supports `--check` and `--help`; unknown/extra arguments are rejected before running the helper. EN/RU guides and Readme use these commands.

Exit codes: 0 — success, 1 — Check differences/file processing errors, 2 — wrapper argument, version, configuration, or environment errors. The helper checks profile availability and loading before processing the first file.

Verified **13 scenarios**: help for both commands, invalid/extra arguments, both readonly Check paths from another cwd, path with spaces, Check with differences, Apply and subsequent clean Check on a separate temporary fixture, rejection on a different Uncrustify version. The fixture additionally verifies exclusion of root `vendor`, nested `third_party`, and a generated contract. Hashes of all 93 real C/C++ files before and after readonly/error invocations matched. SDK/Windows functional tests were not repeated: engine and application code did not change.
