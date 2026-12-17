# Catalog of independent screens and styles

[Русский](readme_project_storage.ru.md)

The `lvgl-project-catalog-1` standard is the filesystem representation of **one changes layer** in `ProjectService`. The base remains in firmware or another `ProjectSource`. The catalog creates no extra priority layers, does not change the screen/style ABI, and is not a file manager.

Application code only knows the name: `projects.load_screen("radar", reply)`. Paths, partition, mount, and policy are set by the application; browser and MCP discover contents through the service.

## Where to inspect

- `GET /api/project?action=info`: `screens`, `styles`, `catalog.documents` — the combined set including base and changes. Each document returns `kind`, `name`, `origin` (`base`/`changes`), `location`, and `bytes`.
- `GET /api/project?action=screen&name=radar` and `action=style&name=radar_grid`: a single executable CBOR document. `action=read` returns the complete merged project.
- In the editor: **Project → MCU screen and style catalog**. "Open from MCU" loads the entire set into the normal screen and style lists. Connecting and reading do not switch the LCD.
- In code: `ProjectService::status().documents`, `read_screen`, `read_style`. `base`/`changes`/`media` report permissions and actual configured media. SD is not configured on this bench; card presence is not probed.

Simply placing an arbitrary file on storage does not add it to the project. **The index is the source of truth.** Adding, removing, and renaming run through a project transaction; the adapter publishes the catalog and its corresponding files. The PC compiler builds the initial image.

## Storage format

`CatalogProjectStore("/project")` uses the layout below. The filesystem can be flat: all filenames are at most ten ASCII characters long.

| Name | Purpose |
|---|---|
| `catalog.0`, `catalog.1` | Two verified index generations |
| `0s000.cbor` … `0s127.cbor` | Independent screens of bank 0 |
| `1s000.cbor` … `1s127.cbor` | Independent screens of bank 1 |
| `0t000.cbor` … `1t127.cbor` | Independent shared styles of both banks |

File numbers are internal storage slots, **not screen/style identifiers**. The stable document name lives in the index. Reordering may change physical slot paths.

The index uses an `LVPROJ01` wrapper: 8 B magic, `generation` `uint64 BE`, payload size `uint64 BE`, CBOR payload, and `FNV-1a-64` `uint64 BE` over all preceding bytes. Checksums detect corruption; this is not cryptographic authentication.

Payload shape (diagnostic notation; `manifest` here is binary CBOR):

```text
{
  format: "lvgl-project-catalog-1",
  base: "<16 hex: exact base project fingerprint>",
  manifest: h'<CBOR manifest>',
  screens: {radar: {file:"0s000.cbor", bytes:868, hash:"<16 hex>"}},
  styles: {radar_grid: {file:"0t000.cbor", bytes:98, hash:"<16 hex>"}},
  screenOrder: ["dashboard", "radar", "trip"],
  styleOrder: ["panel", "reading", "caption", "radar_grid"]
}
```

The example illustrates field layout rather than a complete index. Maps carry only deltas relative to base: a file descriptor or `null` for deletion. `manifest` is complete, and order arrays describe the merged project; style dependencies are ordered by the PC compiler. Every file's byte length and FNV hash are verified. Only slot-assigned filenames are valid: arbitrary paths and `../` are rejected. The binary project envelope and catalog are distinct formats; UI JSON/CBOR opens the **complete project**, not the internal index.

On save, the adapter writes documents of the inactive bank, flushes/syncs, and writes its index last. The active bank stays untouched. On startup, it selects the higher generation whose index **and all referenced files** pass verification; after an interrupted write, the previous bank is chosen. If both copies are damaged or the base changed, an explicit error is raised; there is no automatic formatting or silent data loss. Physical power-loss durability also depends on the filesystem and flash driver.

Slots are reused; unused slots in the inactive bank are removed before publishing the index. Unrelated files are left untouched. After an interrupted write, unindexed slots may remain and will be cleaned up on the next write to that bank. Limits: up to 128 screens and 128 styles, bench total executable project up to 262144 B. Free filesystem space and its overhead reserve also constrain writes. A write failure never publishes the new state into RAM.

## S3 bench: ROM + final 4 MiB

`examples/s3_style_lab/main/project_config.hpp` mounts built-in SPIFFS `/project`, partition `project`, with `format_if_mount_failed=false`. When the mount is unavailable, only the ROM base is accessible and writes are disabled. The core and catalog adapter do not depend on SPIFFS or ESP-IDF; other hardware supplies a different path or medium.

SPIFFS partition: `0xC00000`, size `0x400000`, end `0x1000000` (16 MiB). NVS `0x9000`, PHY `0xF000`, and application `0x10000`/5 MiB are preserved. During this migration, the factory bootloader had an 8 MiB flash-size header; its existing code was preserved while the size header was patched to 16 MiB with SHA recalculation via `esptool`. Routine updates do not rewrite that header.

The UI image is built from `examples/s3_style_lab/project/demo.mjs`:

- ROM: `dashboard` — four pressure/temperature readouts, native GPS speedometer, GPS status; shared `panel`, `reading`, `caption`.
- SPIFFS: `radar`, `trip`, independent `radar_grid`.
- When preparing with `--preserve`, previous user screens are preserved as `workbench-<name>` along with their styles. The original full project is also saved on the PC. Name collisions are never hidden silently.

TPMS/GPS/radar readings are demonstration data and labeled as such on the LCD. Real sensor drivers, GNSS, and live data bindings are not wired into this project.

```powershell
# Build the app and prepare files, without flashing the device.
& tools/build_s3.ps1 -PreserveProject <previous-project.cbor>
& tools/build_project_fs.ps1
# Explicit initial provisioning / replacing the entire FS contents!
& tools/deploy_s3.ps1 -Port COMx -ExpectedMac 02:00:00:00:00:01 -ProvisionFilesystem
# Subsequent updates: app only; the filesystem is preserved.
& tools/deploy_s3.ps1 -Port COMx -ExpectedMac 02:00:00:00:00:01
```

`-PreserveProject` is optional. Device/port/MAC are always re-verified. `-ProvisionFilesystem` **replaces the entire filesystem partition** with the prepared image; this is not a normal project save. Day-to-day edits are written via explicit service/editor commands. The initial image and diagnostic index JSON reside in `local/project-image/`; `base.json/.cbor` and `project.json/.cbor` can be opened in the editor.

When a strict screen ABI changes, export the old catalog to full JSON first. `build_s3.ps1 -ProjectJson <export.json>` recompiles it with the current codec while preserving original names, IDs, entry, and styles; an optional BLE example can be added as a separate screen. After inspecting the prepared output and running `build_project_fs.ps1`, use explicit `deploy_s3.ps1 -Port COMx -ExpectedMac MAC -UpdateFilesystem`. This mode requires an identical live partition table and flashes only the application and SPIFFS; bootloader, NVS, PHY, and partition table stay untouched. Before replacing the FS, verify the live project `revision` did not change after export. For routine app updates, omit both filesystem flags.

For other applications, `compileCatalog(base, project, capabilities)` is exported from `@lvgl-cbor/project-codec/catalog`. It generates the complete initial bank file set. PC helper `inspectCatalog` verifies an image prior to packing. The filesystem and its layout remain the firmware's choice; the catalog format is shared.
