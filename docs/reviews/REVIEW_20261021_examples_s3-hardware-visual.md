# S3: Flashing and Visual Editor

[Русский](REVIEW_20261021_examples_s3-hardware-visual.ru.md)
Date: 2026-10-21. Separate explicit permission from the owner: flash S3 and verify changing coordinates, colors, and border via the web UI. Then the owner requested replacing the main JSON editor with visual controls for all properties.

## Flashing

Re-identified ESP32-S3 rev0.2, Flash 16 MB, and PSRAM 8 MB. Identifiers and port are recorded in ignored `local/s3-deployment.json`. The live partition table was read and compared against the built one: matched. Only the application was written from `0x10000`, 1,295,280 bytes; data end `0x14c3b0`, within factory `0x500000`. Esptool 5.1.0 verified the hash. Bootloader, partition table, and NVS were not reflashed.

Local Wi-Fi configuration was prepared from an ignored file of an already verified S3 example; values were not printed and are not included in sources. Esptool 5.1 was installed into a separate local venv. Shared environments and the neighboring project were not edited.

Boot: project `lvgl_cbor_style_lab`, ESP-IDF 5.4.0, LVGL 9.4.0. PSRAM 8 MB / 80 MHz, memory test OK. The device obtained an IP and serves the embedded graphical interface. SHA256 of all three unpacked assets from the device matched `frontend/dist`.

At the control measurement: uptime 402,784 ms, internal heap 59,703 B, PSRAM free 5,604,312 B, 11 tasks, WS received/applied **27/27**. This is a short hardware check, not a long-term load test.

## Verification with Real LCD

1. The owner confirmed the initial text `lvgl-cbor / Style Lab` and frame on the physical panel.
2. Through the web UI fields, X=220, Y=180, background `#2244AA`, border 8 px, green border were set. After rendering, the MCU returned these actual values. The owner specifically replied: **"Yes, everything changed"** to the question about movement, blue background, and thick green border.
3. Through the same controls, position was changed to X=40/Y=260, border width and color, colors, and Montserrat 20 were selected. The owner continued changing fields with auto-apply; subsequent MCU responses reflected the changes.
4. Saved a real response with X=40/Y=260, W=420/H=150, border=15, radius=0, frame_count=5196. Background `#0E15CD` produced framebuffer pixel RGB565 **2233**; border `#FFCC00` — **65120**. Both values match the conversion of the given RGB888 to RGB565 exactly. These pixels are read after synchronous refresh and frame transfer to the RGB driver, rather than echoed from the input packet.

Response: `local/s3-browser-readback.json`. Firmware/USB/build logs and private deploy manifest are in `local/`. The image below is a screenshot of the web UI, not a photograph of the physical panel. The physical change was confirmed by the owner separately.

## Testbed Fixes at Startup

Initially COMx temporarily disappeared; after reconnecting, esptool 5.1 re-confirmed the target S3. No other board was flashed.

The original network configuration stopped responding to INFO after WS connection. The effective yaidfws limit was verified: 4096 bytes per frame. In the demo, input is capped at 3584 bytes with headroom for the response, the queue and response buffer were reduced, freeing about 27 KiB of static internal RAM; HTTP is configured to close regular connections and support up to 12 sessions. Console was moved to USB Serial/JTAG, and IP/INFO diagnostic log entries were added. After these changes, INFO, WS, rendering, and the task table worked simultaneously. Individual causes of the previous hang were not isolated; a defect in the neighboring library is not claimed as proven.

Full firmware with Wi-Fi and embedded visual frontend: static RAM 129,096 B, linker Flash 1,294,876 B. This is not the cost of the parser or style-runtime alone.

## Editor and Table

139 JS tests — PASS, including 4 checks of the visual model: coverage of all 119 properties, preserving margins when expanding shorthands, removing a property, and validity of initial values. Production build — PASS. Real geometry fields, HEX/color picker, font select, and auto-apply were verified. The generator preserves 128 indices / 26 signatures without renumbering.

The `"Парам."` (Params) column in the reference table was narrowed to a 46 px width request (under auto-layout, the header minimum applies), background matches Sig #. All numeric columns center a fixed-width block and right-align digits within that block; tabular monospace figures are used. Changes were applied to both HTML and the generator.

Editors exist for all properties, but specialized pointer parameters require registered resources. In this example, only fonts are provided; uploading new images/fonts/animation resources is not implemented. The visible effect of each of the 119 properties was not measured on a single label.

The hardware verification screenshot is stored outside public documentation.
