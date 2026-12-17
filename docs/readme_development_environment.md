# Recommended ESP32 Project Environment

[Русский](readme_development_environment.ru.md)
This is a **recommended reproducible default configuration**, not a mandatory
disk layout and not a prohibition on other paths, versions, or isolated environments.
An alternative configuration is acceptable when chosen explicitly and verified separately.
Versions in the standard profiles are pinned for repeatability; this is not a requirement
to reinstall an already working system or automatically delete other SDKs.

## Directories Without Username Coupling

`<sources-root>` is any chosen location for sources. Repositories should preferably be
placed side by side: the examples use the neighboring `NaWServer` component.
`<pio-core>` defaults to `~/.platformio`; on Windows this is
`%USERPROFILE%\.platformio`, in PowerShell — `Join-Path $env:USERPROFILE '.platformio'`.
`<pio-packages>` defaults to `<pio-core>/packages`.

```text
<sources-root>/
  NaWServer/
  NaCBORUIforLVGL/
  NaBTools/

<pio-core>/
  penv/                         PlatformIO CLI and its Python
    Scripts/pio.exe             Windows
    .espidf-5.5.6/              Python dependencies for IDF 5.5.6
    .espidf-6.1.0/              Python dependencies for IDF 6.1, if used
  platforms/                   Platforms managed by PlatformIO
  packages/                    Shared set of SDKs and tools
    framework-espidf-v5.5.6/    SDK sources + submodules + package.json
    framework-espidf-v6.1/      SDK 6.1 package, if used
    <toolchain packages>/      Directory names/suffixes assigned by PlatformIO
    <cmake, ninja, tools>/
  .cache/                      Recoverable download caches
```

On another machine there is no need to mirror someone else's absolute path or account
name. It is preferable to store the SDK once in shared `packages`, without per-project copies;
another layout is fine if configuration references point to it explicitly.
A Python environment and compiled `.pio` objects are not SDK copies.

In projects: `src/`, `include/`, `backends/`, `integrations/` are sources per
each library's purpose; `examples/` are applications; `tools/` are commands;
`docs/` are guides. `.pio/`, `managed_components/`, and ignored `local/` hold
generated dependencies, builds, and local verification. Secrets and private logs
are not copied into public docs and are not committed.

## Versions for Reproduction

| Layer | Baseline version / profile |
|---|---|
| PlatformIO Core | 6.2.0 |
| Python for tools | 3.11.7; separate venvs are created by PlatformIO |
| Espressif32 | 8.0.0 |
| Default ESP-IDF, all three projects | 5.5.6 |
| Additional IDF 6 profiles in NaWServer | 6.1 |
| RISC-V GCC for IDF 5.5.6 | 14.2.0+20260121 |
| RISC-V GCC for IDF 6.1 | 15.2.0+20251204 |
| Xtensa GCC, current NaWServer profiles | 14.2.0+20251107 |
| Xtensa GCC, current NaCBORUIforLVGL and NaBTools profiles | 14.2.0+20260121 |
| CMake / Ninja in the used PlatformIO set | 3.30.2 / 1.9.0 |
| Node.js for frontend/pack/preview | 24.14.0 as baseline; also consider project `engines` |
| LVGL / TinyCBOR in NaCBORUIforLVGL | 9.6.0 / espressif/cbor 0.6.1~4 |

This is a reproduction profile, not a list of the only permitted versions.
Differing Xtensa profiles must not be equated automatically: their current
exact versions are listed above and in the respective `platformio.ini` files.
Other combinations may be chosen explicitly; a successful build of one combination alone
does not prove compatibility of another or functionality on hardware.

## Preparing Another Workstation

1. Clone the required repositories side by side in `<sources-root>`. For `NaCBORUIforLVGL`
   and `NaBTools` research examples, neighboring `NaWServer` is needed.
2. Install PlatformIO Core and a compatible Python. When frontend is needed,
   install Node.js and run `npm ci` in the directory specified by the project.
3. Prepare the SDK in the chosen `<pio-packages>`:
   - 5.5.6 — official Espressif tag `v5.5.6` with recursive submodules;
   - 6.1 — package `platformio/framework-espidf@4.60100.0`, if IDF 6 profiles are needed.
   In the baseline layout, directories are named `framework-espidf-v5.5.6` and
   `framework-espidf-v6.1`. When moving a package, preserve its `package.json`
   and existing `.piopm` metadata; do not overlay an SDK onto an existing version.
4. For a git installation of 5.5.6, add PlatformIO `package.json` metadata:

   ```json
   {"name":"framework-espidf","version":"3.50506.0"}
   ```

   This is the PlatformIO packaging version; the SDK itself remains ESP-IDF 5.5.6.
   `symlink://` in standard profiles points to this directory without copying the SDK.
5. Install the toolchain packages specified in the profiles via PlatformIO.
   On a new machine, installing dependencies may require network access; when checking
   an already prepared machine, first check for the presence of the required packages.
6. Build the needed explicit profile with the commands from your project's guide.
   Check `PACKAGES` in output and `idf_path` in `project_description.json`.
   Restore credentials separately; a build does not imply permission to flash.

## Other Paths and Versions

Standard INIs use standard PlatformIO defaults, so paths can be
overridden without a username and without editing shared files:

```powershell
$env:PLATFORMIO_CORE_DIR = '<chosen-pio-core>'
$env:PLATFORMIO_PACKAGES_DIR = '<chosen-pio-packages>'
# Then run your project's normal build command.
```

Without `PLATFORMIO_PACKAGES_DIR`, `packages` of the selected Core is used.
PowerShell wrappers with `-CoreDir` accept another Core; the CLI is taken from it
if installed there, otherwise from the standard user installation.
A standalone `pio` may be installed separately and found via PATH.
`.ps1` scripts and `Scripts/*.exe` paths in examples refer to Windows;
for another OS, use its CLI installation and corresponding commands.

If the SDK directory name, SDK version, or toolchain changes, explicitly modify
`platform_packages` in the selected profile or use a separate config
via `pio run --project-conf <configuration.ini>`. Old logs are not an
instruction to silently revert to an earlier SDK. Document chosen deviations and verification
results separately; do not treat this baseline layout as a hard restriction.

## Explicit ESP-IDF Component Names

The root ESP-IDF component allows setting dependency names via CMake parameters
`NA_CBOR_LVGL_COMPONENT` and `NA_CBOR_CBOR_COMPONENT`. Defaults remain `lvgl`
and `cbor`. If an application intentionally builds without Component Manager, using
already prepared managed components, you can pass
`-DNA_CBOR_LVGL_COMPONENT=lvgl__lvgl` and
`-DNA_CBOR_CBOR_COMPONENT=espressif__cbor`. These parameters select existing
components and do not download dependencies. The application itself is responsible for completeness
of the prepared dependency set and setting `IDF_COMPONENT_MANAGER=0`.

For early ESP-IDF dependency evaluation, the same names can be passed
via environment variables `NA_CBOR_LVGL_COMPONENT` and `NA_CBOR_CBOR_COMPONENT`.
They take precedence over cache parameters and are inherited by the separate
CMake process for early requirements expansion.
