# Network Time Synchronization Verification

[Русский](REVIEW_20261023-3_network_ntp-time-sync.ru.md)

Date: 2026-10-23. Verified on ESP32-S3 with ESP-IDF 5.4 and stock SNTP.

## Method

Checked SNTP startup after obtaining an IP address, DNS resolution from the controller itself, a standard HTTP request, and independent UDP NTP queries. Comparing against another client on the network is used only as a control: it does not confirm controller reachability.

An IP address and successful DNS do not guarantee internet access. Redirection of a regular HTTP request to an authorization page indicates restricted access. In that state, SNTP can remain `syncing` with no response. Checking outbound ports and separate sockets distinguishes network unreachability from a client error.

## Result

After granting internet access to the controller, stock SNTP synchronized without modifying the implementation or the server list. After booting clean firmware, synchronization repeated automatically. Through the API, confirmed `syncState=synchronized`, advancing seconds, empty `error`, and `bindingErrors=0`; clock and status were verified on the LCD.

Temporary diagnostics were removed from the production firmware. The saved UI project was not modified; the filesystem and NVS were not rewritten. Specific network parameters, device identifiers, logs, and access details are excluded from public documentation.
