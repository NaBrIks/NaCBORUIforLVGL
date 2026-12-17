# Recommended Shared ESP-IDF 5.5.6

[Русский](readme_shared_idf.ru.md)
This is the provided baseline configuration for reproducibility, **not a mandatory restriction** on SDK location or on other explicitly chosen versions. Full [directory structure, versions, and moving to another workstation](readme_development_environment.md).

By default `~/.platformio` is used, on Windows `%USERPROFILE%\.platformio`. Baseline profile SDK: `<pio-packages>/framework-espidf-v5.5.6`. `symlink://` points to the chosen packages without copying the SDK into the project. `PLATFORMIO_CORE_DIR` and `PLATFORMIO_PACKAGES_DIR` allow choosing other paths; scripts with `-CoreDir` accept an explicit Core location.

Current profiles pin Espressif32 8.0.0, ESP-IDF 5.5.6, and GCC 14.2.0+20260121 for repeatability. Other combinations are configured with a separate explicit profile/config and verified separately. The SDK and its PlatformIO metadata should be prepared in advance for the chosen profile. Historical reports with IDF 5.4.0 describe earlier checks and do not override the current configuration.

From the repository root:

```powershell
./tools/build_s3.ps1
./tools/build_s3.ps1 -WithoutEditor
./tools/build_s3.ps1 -WithoutProjectApi
./tools/build_s3.ps1 -WithoutProject
```

`tools/build_project_fs.ps1` uses the IDF 5.5.6 Python environment and the SPIFFS generator from the same shared SDK. That command only creates the image and does not write Flash. The local Component Manager workaround in `local/idf-manager-libs` is no longer needed: the shared environment already includes a compatible manager for LVGL 9.6.0.

The script also sets `CONFIG_LWIP_SNTP_MAX_SERVERS` to 3 in existing generated profiles: this value is required for the three servers in the example's SNTP initializer. Other local profile settings are preserved.

HTTP routes and adapters use the typed `NaWServer::HttpMethod`; transport remains in the sibling `NaWServer` component.
