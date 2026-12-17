# S3: Tree Diagnostics and Actual Frame

[Русский](REVIEW_20261110_examples_s3-layout-diagnostics.ru.md)

## Result

The software pipeline on the 7-inch ESP32-S3, LVGL 9.6 was verified. The physical LCD was confirmed by the owner after power recovery on the original working firmware; experimental hardware edits were reverted: the original project with Setup and three application pages was preserved with no revision change. Real 800×480 RGB565 frames were received. After verification, diagnostics were turned off and parameters returned to 3 px / 75%; Setup is open. Windows Designer was left connected to S3 via Direct API. The catalog and selected endpoint persisted across app restart. The model key was not leaked to logs.

## Implementation

Windows and S3 share the common binder `examples/common/layout_debug`, the same `LayoutDebugOptions`, runtime styles, and A1 masks. There is no separate renderer. Levels have independent flags and outline/label colors. Global settings: 1–16 px width, label opacity, number or G/F. Levels are displayed according to actual tree depth; depths 0–4 are available on the verified Setup screen. Settings are temporary and the project is not saved. For objects without Grid/Flex, G/F mode produces no layout letter. Depth metadata is published up to 4 Hz; commands are executed by `DataApi` via CBOR.

`GET /api/view/frame` is served by the same NaWServer. Format: BMP16 RGB565, BITMAPINFOHEADER40, BI_BITFIELDS, F800/07E0/001F masks, top-down, DWORD stride. An 800×480 snapshot occupies 768066 bytes of PSRAM and is allocated only on request. PNG is not encoded on the MCU. One immutable snapshot is leased by the response; UI does not overwrite the leased buffer. Copying is performed by the LVGL task after refresh, with preparation rate-limited to 1 Hz. The first GET may return `503 frame_warming_up`, and a concurrent one `frame_busy`, with `Retry-After: 1`. The client performs at most two retries. `frame_memory` allows a new attempt on the next manual request. Remote input is not advertised. The MCP/JSON-authoring compiler is not enabled on S3.

S3 uses the synchronous TCP configuration of NaWServer. Therefore the frame is sent via standard `sendSource`, holding the RAII lease until the send returns. While sending a large frame, the HTTP worker is occupied by the transfer; this is not a concurrent video stream. Managed mode was not enabled for the sake of snapshots. PNG is encoded on the client.

## Verification

- JS suite: 372/372 PASS; BMP16 preflight and bounded warming/busy retries.
- S3 build: SUCCESS, static RAM 84956 B, Flash 2070157 B. These are sizes of the entire firmware; the lazy snapshot is not included in static RAM.
- Before writes, chip/MAC, real partition table, and OTA CRC were confirmed. Only the active app OTA slot was written; write hash verified. NVS, filesystem, bootloader, partition table, and OTA metadata were not written. NTP was not modified.
- Saved project matched completely before and after, including revision.
- Via CBOR, verified off state, outlines and labels, G/F, and return to OFF. Verified BMP16 size/header and pixel differences when toggling diagnostics.
- From real MAUI, verified outline and label of level 3, G/F, 5 px width, 128/255 opacity, and outline color; values cross-checked against the source on S3. A real frame is displayed in MAUI and controls are available. After verification, initial diagnostic parameters were restored; zero binding/queue errors.
- After frame transfers, `boot_id` is stable and repeated uptime check succeeded. Hardware identifiers, network addresses, baseline, and frames remain in ignored `local/`.

## Fixes During Hardware Verification

The first run uncovered a missing `ui` group before installing the binder; mandatory registration was added. After manual BOOT, firmware was restored. The second check revealed incompatibility of `sendOwnedSource` with the synchronous TCP configuration on S3; supported `sendSource` was used without increasing server configuration. Intermediate failed attempts were not counted as successful acceptance.

Also fixed the literal `SettingsNotice` label in MAUI settings. Windows build completed with zero warnings and errors; the fix was verified after restart. Physical LCD acceptance without a camera is not claimed: a frame of the actual framebuffer was verified.

## Browser Acceptance on Actual S3

Headless Chromium opened the built-in editor at `/` on the board itself. Received two BMP16 RGB565 frames 800×480 / 768066 B; verified offset 66 and masks F800/07E0/001F. Three `warming503` responses with `Retry-After: 1` were handled without a false red error. The image fits inside the viewer; returning to `Layout` stops frame requests. Passive switching of authoring pages and tabs did not alter shell/setup on S3. No API writes, render WebSocket commands, or browser exceptions occurred. Project and revision matched before and after. Screenshot and measurements reside only in ignored `local/`.

## Physical LCD: Additional Owner Check

After software acceptance, the owner reported cyclic W/R/G/B fills on the physical screen despite a correct framebuffer. This refutes claiming complete display output success: the frame confirms memory/rendering, not the panel itself.

Per the [official Waveshare Rev1.2 schematic](https://files.waveshare.net/wiki/ESP32-S3-Touch-LCD-7/ESP32-S3-Touch-LCD-7-Sch.pdf), `LCD_RST` is connected to `EXIO3` of `CH422G`. In the previous sequence, this pin always stayed high. `esp_lcd_panel_reset` for RGB in ESP-IDF 5.5.6 resets the FIFO and LCD peripheral, not the external `CH422G` or the panel itself.

Added hardware reset: `0x12` holds `LCD_RST` low and backlight off, leaving `TP_RST`/`SD_CS` unchanged and `USB_SEL` low. After starting RGB clocks, `0x1a` releases reset, then standard `0x1e` enables backlight. Pins, `PCLK`, and RGB timings were not modified. Built and wrote only app OTA after MAC/OTA and hash checks. Project was preserved, Setup open, `bindingErrors=0`.

The cause of fills as a latched test state is currently a hypothesis. After this firmware, physical inspection by the owner was requested; until their response, the LCD defect is not considered closed.


### Clarification After Owner Response

Hardware `EXIO3` reset did not eliminate cyclic fills. A check after a separate restart without intentional framebuffer requests also produced W/R/G/B. The owner confirmed that this panel previously showed TPMS/Radar/Trip and Setup, and the issue arose around the MCP discussion stage. This is a regression, not accepted hardware work.

A temporary diagnostic build read actual GPIOs: all 20 RGB outputs are enabled, `mux=1`, signal indices match `LCD_DATA0..15, DE, HSYNC, VSYNC, PCLK`. Turning off backlight via temporary `diagnostic.lcd_backlight` was confirmed by the owner on the physical panel; backlight was restored after testing. Changing the registration binder/MCP does not reconfigure these GPIOs.

For a controlled comparison, the earlier UART-console `sdkconfig` is restored; the failed experimental hardware reset is removed, and the original display sequence is restored. Temporary GPIO/backlight diagnostics are subject to removal after localization. Frequencies, RGB timings, and `EXIO6` power were not changed blindly.

## Control Check with Prebuilt Demo Without Compilation

On a separate instruction from the owner, an already built `touch_lcd7` app from October 20 (ESP32-S3, ESP-IDF 5.4.0) was used without any changes or building. SHA-256 of the source file and local copy matched. After MAC/OTA verification, only the active app was written; write hash verified. Prior to that, local raw backups of project SPIFFS and NVS were saved; partition table/bootloader were not written. HTTP confirmed another app running: root replies with HTML and the previous `/api/info` is absent. This is a separate demo for checking the LCD, not Designer/MCP firmware. Visual assessment by the owner was requested; the result is not yet assumed.

## Decisive Power Control Check

The owner confirmed: the prebuilt `touch_lcd7` demo also initially showed only W/R/G/B. After unplugging the cable and waiting, the expected bars and labels appeared. Thus, the control demo required full power removal; normal ESP reset/reflashing and the experimental `EXIO3` reset did not clear this state. By itself, this result does not yet confirm a cold start of our firmware.

Without recompiling, our previously verified full app with bindings, Setup, and RGB565 preview was restored. Write hash verified, saved project matched completely, `bindingErrors=0`. No FS/NVS restore was needed. Temporary GPIO and backlight diagnosis were removed from source; unconfirmed hardware edits and the experimental console switch were reverted. The owner is performing a cold start of our version; physical confirmation is awaited.

## Final Physical Acceptance

The owner confirmed: after another power-off and power-on without BOOT on our previously built firmware, the interface with the bottom menu appeared. Software check after confirmation: original project and revision preserved, `bindingErrors=0`, Setup open; MAUI frame refreshed. There was no recompilation.

During this successful physical recovery, MCU `boot_id` and its uptime continued the previous session. Therefore a cold reboot of the ESP32 itself is not claimed: recovery specifically of the physical LCD after power actions was confirmed. The exact internal cause of the W/R/G/B mode was not established; the experiment showed it persisted across MCU resets and different app binaries and disappeared after panel power actions. No basis was found to link it to MCP or to fix it by altering frequencies.

Temporary diagnostic commands, GPIO dump, and experimental hardware edits were removed from source; the verified working app without them was restored. The full physical defect for the current session is closed by owner confirmation, not solely by the framebuffer.
