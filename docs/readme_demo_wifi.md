# Wi-Fi in the ESP-IDF demos

[Русский](readme_demo_wifi.ru.md)

The network-enabled demos depend on [NaWFstore](https://github.com/NaBrIks/NaWFstore)
through PlatformIO `lib_deps` at `3be125baaaae60da5f29b65079ab7f1a3674b80e`.
The demos set `NAWFSTORE_MAX_PROFILES=5` in the environment's build flags.
This limits new entries. Existing lists of up to eight profiles can be read
and used. The LVGL/CBOR library and the USB-only LilyGO build are independent
of the Wi-Fi manager.

The manager owns connection attempts, priority and retries. The demo uses
`StartupPolicy::application` with Wi-Fi enabled and a zero-second window
(unlimited). It reads the existing list in NVS, namespace `nawfstore`,
slots `cfg0/cfg1`, format NWF1. An optional ignored `wifi_secret.hpp` is
used only to seed a missing store. An empty saved list stays empty. An NVS
or Wi-Fi startup error leaves the local interface available. HTTP/WS use the
existing server and report the address after IP acquisition.

## Partition compatibility

On a shared 16 MiB Waveshare LCD7, preserve the installed OTA table, NVS at
`0x9000` with size `0x6000`, and project SPIFFS at `0xC00000` with size
`0x400000`. The produced app image fits an existing application slot.
The table built by the examples describes factory provisioning on a separate
board. For an existing OTA installation verify the board and its active app
slot and keep the installed table, bootloader and filesystems.
Avoid a full PlatformIO upload on the shared OTA installation.
The LilyGO
build retains its own partition table and uses the profiles on that device.

## Benchmark comparability

Historical Wi-Fi, HTTP, editor and full measurements remain tagged to their
original firmware. Wi-Fi now includes profile loading, the manager and its
retry state. `wifi_initialized` marks completion of NaWFstore driver setup,
including the station network interface and event handlers. The previous
`netif_ready` checkpoint is folded into this step. `wifi_started` includes
profile loading and radio enable. `wifi_connected` is emitted when an IP
arrives within the 20-second startup measurement window. Wi-Fi retries
continue after the window. Comparing time or heap across the migration
requires rerunning the entire pair with the same toolchain, configuration,
profiles, access point and connection outcome. Current builds verify image
sizes only. Runtime measurements require a separate board run.

Build figures from PlatformIO (bytes):

| Profile | Flash | Static RAM |
| --- | ---: | ---: |
| `wifi` | 1,414,149 | 39,980 |
| `http` | 1,597,661 | 40,604 |
| `editor` | 1,830,585 | 40,604 |
| `full` | 1,859,625 | 44,692 |

The benchmark's existing SPIFFS stages write their own `bench-*` files.
Use a dedicated benchmark board for runs where those writes are unsuitable
for the shared project volume.
