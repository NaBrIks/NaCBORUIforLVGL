# Vue/Vite: Resolving Dependency Vulnerabilities

[Русский](REVIEW_20261023-3_web_vue-vite-security.ru.md)

Date: 2026-10-23.

## Changes

| Package | Before | After |
|---|---|---|
| Vue | 3.5.22 | 3.5.44 |
| @vue/server-renderer and other related @vue/* | 3.5.22 | 3.5.44 |
| Vite | 7.1.12 | 7.3.7 |

Direct versions are pinned exactly in `frontend/package.json`, and the tree and integrity hashes are updated in `package-lock.json`. Major versions of direct Vue/Vite dependencies did not change. Required transitive dependencies were also updated: esbuild 0.25.12 → 0.28.2 and entities 4.5.0 → 7.0.1; they are locked in the lock file. `@vitejs/plugin-vue` 6.0.1 is compatible with the selected Vue/Vite versions and was kept. `npm audit fix --force` and disabling audit were not used.

## What the Three High Findings Meant

Audit reported three vulnerable **packages**, not three independent defects:

1. `@vue/server-renderer`: XSS during server-side rendering of a `v-bind` object containing CR in an attribute name; affected range per npm advisory is up to 3.5.42. Installed version 3.5.44 rejects CR in `isSSRSafeAttrName`. The browser editor uses client-side `createApp`; SSR is not connected in it.
2. `vue`: dependent high entry caused by the same server-renderer; resolved by a coordinated update of Vue and its subpackages.
3. `vite`: multiple advisories for the dev server and launch-editor: filesystem restriction bypasses, file reads via WebSocket, Windows path handling, and editor launching. Static asset builds do not run the Vite dev server on the MCU. Default dev mode listens on loopback; this limits network exposure, but does not replace updating.

The initial `npm audit` listed the following direct advisories; their count does not equal the number of package entries:

| Advisory | Severity | Upstream Description |
|---|---|---|
| [GHSA-g2v6-rqmx-r4w6](https://github.com/advisories/GHSA-g2v6-rqmx-r4w6) | high | @vue/server-renderer: XSS via missing CR in attribute-name blacklist |
| [GHSA-4w7w-66w2-5vf9](https://github.com/advisories/GHSA-4w7w-66w2-5vf9) | moderate | Vite Vulnerable to Path Traversal in Optimized Deps `.map` Handling |
| [GHSA-v2wj-q39q-566r](https://github.com/advisories/GHSA-v2wj-q39q-566r) | high | Vite: `server.fs.deny` bypassed with queries |
| [GHSA-p9ff-h696-f583](https://github.com/advisories/GHSA-p9ff-h696-f583) | high | Vite Vulnerable to Arbitrary File Read via Vite Dev Server WebSocket |
| [GHSA-v6wh-96g9-6wx3](https://github.com/advisories/GHSA-v6wh-96g9-6wx3) | moderate | launch-editor: NTLMv2 hash disclosure via UNC path handling on Windows |
| [GHSA-fx2h-pf6j-xcff](https://github.com/advisories/GHSA-fx2h-pf6j-xcff) | high | vite: `server.fs.deny` bypass on Windows alternate paths |
| [GHSA-698v-4r3x-3vcv](https://github.com/advisories/GHSA-698v-4r3x-3vcv) | moderate | launch-editor: escapeCmdArgs() omits % escaping on Windows |
| [GHSA-r825-w8mm-5pxw](https://github.com/advisories/GHSA-r825-w8mm-5pxw) | moderate | launch-editor: Editor CLI flag misinterpretation causing arbitrary command execution for some editors |
| [GHSA-587h-7wmj-h5pm](https://github.com/advisories/GHSA-587h-7wmj-h5pm) | high | launch-editor: `fs.existsSync()` existence check can be bypassed on Windows |
| [GHSA-9jrq-w75r-8gcw](https://github.com/advisories/GHSA-9jrq-w75r-8gcw) | low | Vite: Cross origin script execution through Vite custom middleware |
| [GHSA-rq7h-c2jc-7f22](https://github.com/advisories/GHSA-rq7h-c2jc-7f22) | moderate | Vite: Files outside `server.fs.allow` could be served when project paths match system paths on non-Windows machine |

## Verification

The simulator does not advertise the live `system.clock` source: the expected unknown-source message in the binding form does not confirm clock operation or a real source. Hardware bindings, LCD, and device flashing were not tested in this check. Network settings and NTP were not changed.

An unrelated local BLE edit is not included in this commit; the file checksum is verified before and after work. Raw audit JSON files, local smoke scripts, and editor screenshot remain in ignored `local/`, without environment parameters in the public report.
