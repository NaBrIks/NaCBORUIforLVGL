// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
// DOM transport only. Source/target buttons run the C# registry's existing
// select/apply commands. No binding payload or compatibility rule lives in JS.
export function installDesignerDragTransport(doc) {
    let gesture = null;
    let markedZone = null;
    let suppressClickUntil = 0;
    let delivery = 0;
    const view = doc.defaultView;
    const sourceSelector = '[data-designer-drag]';
    const zoneSelector = '[data-designer-drop]';
    const selectSelector = '[data-designer-drag-select]';
    const applySelector = '[data-designer-drop-apply]';

    function applyButton(zone) {
        return zone && Array.from(zone.querySelectorAll(applySelector))
            .find(button => button.closest(zoneSelector) === zone);
    }
    function markZone(zone) {
        if (markedZone === zone) return;
        markedZone?.removeAttribute('data-designer-drop-active');
        markedZone = zone;
        markedZone?.setAttribute('data-designer-drop-active', '');
    }
    function cleanup() {
        if (gesture?.source?.isConnected) gesture.source.removeAttribute('data-designer-drag-active');
        gesture = null;
        markZone(null);
        doc.documentElement.removeAttribute('data-designer-dragging');
    }
    function cancel() { delivery++; cleanup(); }
    function zoneAt(event) {
        return doc.elementFromPoint(event.clientX, event.clientY)?.closest(zoneSelector);
    }
    function down(event) {
        if (event.isPrimary === false || event.button !== 0) return;
        const source = event.target.closest?.(sourceSelector);
        if (!source || source.getAttribute('draggable') === 'false') return;
        const handle = event.target.closest?.(selectSelector);
        if (event.pointerType !== 'mouse' && !handle) return;
        if (!handle && event.target.closest?.('button,input,textarea,select,a')) return;
        const select = handle ?? source.querySelector(selectSelector);
        if (!select || select.disabled) return;
        cancel();
        gesture = { id: event.pointerId, x: event.clientX, y: event.clientY, source, select, active: false };
    }
    function move(event) {
        if (!gesture || gesture.id !== event.pointerId) return;
        if (!gesture.active) {
            if ((event.clientX - gesture.x) ** 2 + (event.clientY - gesture.y) ** 2 < 36) return;
            gesture.active = true;
            gesture.source.setAttribute('data-designer-drag-active', '');
            doc.documentElement.setAttribute('data-designer-dragging', '');
            gesture.select.click();
        }
        event.preventDefault();
        const zone = zoneAt(event);
        markZone(applyButton(zone)?.disabled === false ? zone : null);
    }
    async function up(event) {
        if (!gesture || gesture.id !== event.pointerId) return;
        if (!gesture.active) { cleanup(); return; }
        event.preventDefault();
        suppressClickUntil = Date.now() + 350;
        const zone = zoneAt(event);
        const ticket = ++delivery;
        cleanup();
        if (!zone) return;
        // Selection can still be rendering. Never force a disabled destination.
        for (let attempt = 0; attempt < 8; attempt++) {
            await new Promise(resolve => view.setTimeout(resolve, 25));
            if (ticket !== delivery || !zone.isConnected) return;
            const apply = applyButton(zone);
            if (apply && !apply.disabled) { apply.click(); return; }
        }
    }
    function nativeDrag(event) {
        if (event.target.closest?.(sourceSelector)) event.preventDefault();
    }
    function click(event) {
        // Suppress only the browser's trailing click, not our command clicks.
        if (event.isTrusted && Date.now() < suppressClickUntil) {
            event.preventDefault();
            event.stopImmediatePropagation();
        }
    }
    function key(event) { if (event.key === 'Escape') cancel(); }
    const registrations = [
        ['pointerdown', down], ['pointermove', move], ['pointerup', up],
        ['pointercancel', cancel], ['dragstart', nativeDrag], ['click', click], ['keydown', key]
    ];
    for (const [name, callback] of registrations) doc.addEventListener(name, callback, { capture: true, passive: false });
    view.addEventListener('blur', cancel);
    return () => {
        cancel();
        for (const [name, callback] of registrations) doc.removeEventListener(name, callback, true);
        view.removeEventListener('blur', cancel);
    };
}

if (typeof document !== 'undefined') installDesignerDragTransport(document);
