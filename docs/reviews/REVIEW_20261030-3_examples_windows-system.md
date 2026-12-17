# Windows Demo: Real CPU, RAM, and GPU, 2026-10-30

[Русский](REVIEW_20261030-3_examples_windows-system.ru.md)

By the owner's instruction, Windows/LilyGO along with shared documentation were first saved in commit `87e5028` and pushed to `origin/master`. Then the Windows example was extended with a system overview. Firmware and boards were not used at this stage.

## Implementation and Boundaries

- One application adapter `SystemMetrics`: PDH collects CPU/GPU and GPU memory, `GlobalMemoryStatusEx` — physical RAM, DXGI — adapter names/capacities.
- Four fixed typed sources. One background collector, one replaceable snapshot. Only the UI thread publishes CBOR to the shared `DataRegistry`.
- 32 history samples each; initial/unavailable samples are gaps. History accumulates off-screen; turning off the speed generator does not stop it.
- Standard nested JSON page, four bottom navigation items. Layout of the built-in demo adapts to the detected number of processors/adapters.
- One optional native component `demo:history_plot`, method `series` with bounded `{label, history}`. Metadata and CBOR go through the existing catalog and dispatcher. Core, ABI, editor, LilyGO, and shared modules were not expanded.
- Windows SDK provides `pdh` and `dxgi`; no new packages, WMI, or vendor SDKs.

Total CPU is `% Processor Time`, not frequency-weighted Processor Utility. Processors are logical, including SMT, sorted numerically by group/index. GPU: sum of processes on one physical engine, then maximum across engines; parallel engines are not summed. Dedicated/shared memory is for the whole adapter; capacity is from DXGI, not process budget. Shared GPU memory is already included in RAM.

Example limits: up to 64 logical processors and four hardware GPUs; total CPU covers the entire device, while `count`/`displayed` indicate the list limit. For large topologies, there is local scrolling. Hot topology change requires a restart. The array of a single PDH counter is limited to 4 MiB, at most three read attempts when the process list changes. Nominal frequency 1 Hz.

## Verified Acceptance

- Release build on real LVGL 9.6.0 — PASS.
- Real computer: **32 logical processors, two GPUs**. Readings arrive for all processors, and load, dedicated, and shared memory arrive for both GPUs.
- All 32 samples of total CPU were obtained by real collection; history grows while Settings is open and `demo.running` is stopped.
- CPU/RAM within ranges; `used + available = total`, RAM % matches bytes.
- No binding errors or queue drops. Sources are accessible via the shared catalog.
- Four schemes preserve instance and geometry; lines read corresponding colors from shared styles. All visible 32/2 components fit inside 800×408.
- Unavailable samples produce an empty chart with grid, without shifting geometry. Invalid value 101% is rejected; previous page is preserved.
- Labels of all processors at 100.0% do not wrap; geometry is constant.
- Hidden integration check of the previous 12 types, events, writeback, nesting, JSON/CBOR, reopening, and scheme persistence — PASS.
- Shared JS tests: **309/309**; `contract:check` — PASS, ABI unchanged. Compilation of 0/0, 32/2, and 64/4 topologies fits within existing limits.
- Browser editor production build — PASS.
- New Release EXE installed and launched by the standard launcher without window activation; verified build/installed hash match and successful load message. Existing user scheme selection preserved.
- Description of the Windows module in SeMaps updated via real MCP, save confirmed; `semaps check` — no remarks. Map geometry was not changed; a new map render was not obtained: MCP requires an open SeMaps editor.
- Programmatic events stay inside LVGL. OS keyboard, mouse, and activation of user windows were not used.

During visual acceptance, fixed wrapping of small chart labels, missing glyphs in the compact font, and a truncated GPU memory line. Real LVGL snapshots were checked: CPU/RAM/GPU and all 32 mini-charts are visible together. GPU selection by LUID was made case-insensitive: PDH and DXGI use different hex digit case. Missing value remains distinguishable from zero load.

Commands: `npm test`, `npm run contract:check`, `npm run player:test`, `npm run player:test-system`. The latter check can accept a path to the Release EXE and `--require-gpu` to explicitly require GPU counters. Measurements, real adapter names, and environment snapshots remain in ignored `local/windows-system`; build and diagnostic logs are also not published.

## Primary References

- [Microsoft: PdhAddEnglishCounterW](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw)
- [Microsoft: PdhGetFormattedCounterArrayW](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhgetformattedcounterarrayw)
- [Microsoft: GlobalMemoryStatusEx](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-globalmemorystatusex)
- [Microsoft DirectX: GPUs in the Task Manager and Busiest Engine](https://devblogs.microsoft.com/directx/gpus-in-the-task-manager/)
