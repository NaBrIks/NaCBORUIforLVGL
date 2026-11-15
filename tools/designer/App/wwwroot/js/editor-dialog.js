// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
const previous = new WeakMap();
export function open(element) {
    previous.set(element, document.activeElement);
    if (!element.open) element.showModal();
}
export function close(element) {
    if (element.open) element.close();
    const target = previous.get(element);
    previous.delete(element);
    if (target?.isConnected) target.focus({ preventScroll: true });
}
