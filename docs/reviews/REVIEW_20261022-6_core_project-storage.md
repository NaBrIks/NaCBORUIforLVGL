# Verification: File Project Catalog, TPMS/GPS, and S3

[Русский](REVIEW_20261022-6_core_project-storage.ru.md)
Date: 2026-10-22. Scope: lvgl-cbor only. Continuation of ProjectService verification; the previous report describes the stage with RAM storage. The current testbed uses a persistent SPIFFS catalog.

## Result

- ROM base: dashboard, four pressures/temperatures, native GPS speedometer, and GPS status; shared panel/reading/caption. Base CBOR 2600 B.
- FS: radar, trip, workbench-main; independent radar_grid and saved user accent/style_1. Final project CBOR 5278 B. The previous project before migration was read to local/project-before-filesystem.cbor/.json and included in Workbench; the original copy is also preserved.
- Values are labeled DEMO. Real TPMS/GNSS sources and bindings are not connected.
- Formalized lvgl-project-catalog-1: independent CBOR documents, exact index, origin/location/bytes via ProjectService and API. In editor: Project → MCU screen and style catalog. No special editor branches for radar.
- Styles are listed on the left; top selector removed. Tree/styles right-click menu, visible icons, and node move were verified at the previous stage; the current list of six styles and catalog were re-verified in the browser.

## Placement and Installation

COMx, ESP32-S3 rev0.2, MAC 02:00:00:00:00:01, Flash 16 MiB, PSRAM 8 MiB. Partition project/SPIFFS added by explicit owner request: 0xC00000, 0x400000 B, end 0x1000000. The first three table entries NVS/PHY/factory are preserved byte-for-byte; NVS was not written.

The original bootloader declared 8 MiB and rejected the new table. Its valid image was read sector-by-sector and verified with esptool image-info. Code, DIO, and 80 MHz were preserved; using esptool, only the Flash size in header 0x3F → 0x4F was changed with validation SHA recalculation. After this, the testbed booted. Subsequent updates wrote only the application; FS survived them.

Current BIN: 1573136 B; SHA256 53a7d66ea775d53142da1d2fe9e1dd30b1c38cf5b34df56321949130e3864cab. Address 0x10000, hash verified. IP 192.0.2.1. Final boot s3-f3b79d3b, saved revision 11cf6e7860a3b3ec, base 9bc57d284f68ca71.

SPIFFS: partition 4194304 B; usable capacity 3848081 B; used 34387 B after tests. On initial installation, 6526 B were used. Embedded site: 519589 B raw files / 178299 B gzip in Flash, 8 assets. PC reference docs are not included. Editor HTML/JS and project documents are stored separately; localStorage holds only a draft for a specific browser origin.

## Checks

- 252 JS tests; 6 MCP tests; native regression on real LVGL 9.6/TinyCBOR. Contracts style v2/screen v3 verified, fingerprints unchanged.
- Native catalog: initial boot, two banks, newer generation with corrupted document rolls back to intact one, corruption of both copies returns error, unavailable storage leaves ROM read-only; cleanup deletes only unused slots and preserves application.txt.
- Final hardware run: 8 checks, project 13649 B, boot s3-540ddace. Preview does not save, save does not switch display, full readback matches, stale revision is rejected, depth 12 with native array executes, unknown name/truncated transfer are not published.
- New storage_probe screen and same-named shared style were saved via API, confirmed after restart, and loaded by name; then removed by explicit transaction. Additionally, final full CBOR before/after the last reset matched byte-for-byte, entry dashboard loaded automatically.
- All four screens were loaded by name: dashboard (23 nodes/150 methods), radar and trip (7/52 each), workbench-main (5/32). Dashboard and radar were photographed with a real USB camera. Exposure restored.
- s3-no-project build: BIN 1504816 B; ELF/nm: ProjectService=0, CatalogProjectStore=0, ProjectApi=0, esp_spiffs symbols=0. This profile was not flashed.

## Issues Found and Fixed

Checking each of 256 missing slots stretched finish to 13.758 s; one client timed out after an already successful commit. Cleanup was replaced with a single listing of actual files. Discovered an ESP-IDF 5.4 SPIFFS quirk: a former END_OF_OBJECT from fread is reported as EIO on the first directory EOF. A single retry read gets the cleared EOF; a repeated error still aborts commit. Media is not formatted and errors are not replaced with an empty project.

After the fix, finish took 0.307–0.343 s in control requests. Full test transfer over Wi-Fi: 2895 ms (a specific measurement, not a promise of constant latency). Transaction helper objects and large status snapshot were moved from HTTP stack to heap; save_project/Impl::save frames are 80 B each. After the final load run, measured minimum free httpd stack: 492 B. The neighboring server and its task size were not changed.

Software reboot was tested, not sudden physical power loss. Corrupted-file/rollback tests were executed on PC. Power-fail resilience of SPIFFS itself was not separately certified. SD is not configured, physical card presence is not checked. Testbed project limit is 262144 B; physical FS capacity and overhead margin also limit writes.

## Code and Evidence

Guide: ../readme_project_storage.md; decision: ../adr/ADR_20261022-3_core_project-catalog.md. Code: include/lvgl_cbor/project_service.hpp, src/project_catalog_store.cpp, packages/project-codec/catalog.js, examples/s3_style_lab/project/demo.mjs, main/project_config.hpp. Preparation/flashing: tools/project_image.mjs, build_project_fs.ps1, deploy_s3.ps1. Regular deploy does not write FS; -ProvisionFilesystem explicitly replaces its entire image.

local/project-fs-hardware-final.log, project-hardware.json, project-persistence.json, project-persistence-final.log, project-fs-final-device.json, project-fs-module-symbols.json, s3-deployment.json, s3-partitions-after-fs.bin. Photos project-dashboard-final.jpg, project-radar.jpg. Browser screenshots project-filesystem-catalog.png and project-filesystem-styles.png. Export: project-final-project.json/.cbor. Local files are ignored by Git. Commit/push were not performed.
