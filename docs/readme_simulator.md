# Fast Site Development

[Русский](readme_simulator.ru.md)
For real LVGL without a board, use the standalone [Windows Player](readme_windows_player.md). Below describes specifically the browser CSS preview.

Launch: `RunSimulator.cmd` at the root or `npm run sim`.
Address: http://127.0.0.1:5298/?sim=1.

Edit files under `frontend/src`: Vite updates the page immediately upon saving. Building and flashing are not needed. To stop the server in the console: Ctrl+C.

This is a browser simulator of the site: test `INFO` and tasks, validation and echo of binary CBOR. LVGL and LCD are not executed, and firmware application is not verified. Memory is not simulated. The mode is explicitly indicated. Any saved board address is neither used nor overwritten. The editor saves style changes as usual.

For a real board: `npm run dev`, URL without `?sim=1`, then connect to the board's HTTP URL.
