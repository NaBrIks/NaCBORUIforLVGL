// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
const sides = ['left', 'top', 'right', 'bottom'];
const arrow = { left: '←', top: '↑', right: '→', bottom: '↓', tabs: '▣' };
const clamp = (value, min, max) => Math.min(Math.max(value, min), Math.max(min, max));
const inside = (rect, x, y) => x >= rect.left && x <= rect.right && y >= rect.top && y <= rect.bottom;

export function dockPreview(rect, place, fraction) {
    switch (place) {
        case 'left': return { left: rect.left, top: rect.top, width: rect.width * fraction, height: rect.height };
        case 'right': return { left: rect.right - rect.width * fraction, top: rect.top, width: rect.width * fraction, height: rect.height };
        case 'top': return { left: rect.left, top: rect.top, width: rect.width, height: rect.height * fraction };
        case 'bottom': return { left: rect.left, top: rect.bottom - rect.height * fraction, width: rect.width, height: rect.height * fraction };
        default: return { left: rect.left, top: rect.top, width: rect.width, height: rect.height };
    }
}

export function attach(root, reference) {
    const compact = matchMedia('(max-width: 820px)');
    const layer = document.createElement('div');
    layer.className = 'studio-dock-guides';
    layer.setAttribute('aria-hidden', 'true');
    layer.hidden = true;
    const preview = document.createElement('div');
    preview.className = 'studio-dock-marker';
    preview.hidden = true;
    layer.append(preview);
    const global = makeGuides('studio-guide-outer', sides);
    const cross = makeGuides('studio-guide-cross', [...sides, 'tabs']);
    cross.hidden = true;
    root.append(layer);

    let gesture, crossRegion, suppressClick = false;
    const invoke = (method, ...args) => reference.invokeMethodAsync(method, ...args).catch(() => {});

    function makeGuides(className, actions) {
        const group = document.createElement('div');
        group.className = className;
        for (const action of actions) {
            const item = document.createElement('span');
            item.dataset.place = action;
            item.textContent = arrow[action];
            group.append(item);
        }
        layer.append(group);
        return group;
    }

    function clear() {
        if (gesture?.type === 'split') gesture.handle.style.removeProperty('transform');
        if (gesture?.type === 'resizeFloat') {
            gesture.frame.style.removeProperty('width');
            gesture.frame.style.removeProperty('height');
        }
        gesture = undefined;
        crossRegion = null;
        cross.hidden = true;
        layer.hidden = true;
        preview.hidden = true;
    }

    function reportCompact() {
        clear();
        void invoke('ReportCompact', compact.matches);
    }

    function down(event) {
        if (compact.matches || event.isPrimary === false || event.button !== 0 || gesture) return;
        suppressClick = false;
        const handle = event.target.closest('[data-dock-source], [data-resize-split], [data-float-resize]');
        if (!handle || handle.closest('.studio-dock') !== root) return;
        const source = handle.dataset.dockSource;
        const panel = handle.dataset.dockPanel ?? null;
        const frame = handle.closest('.studio-floating-frame') ?? (handle.dataset.floatResize
            ? floatingFrame(handle.dataset.floatResize) : null);
        const region = handle.closest('[data-dock-region]');
        const type = handle.dataset.resizeSplit ? 'split' : handle.dataset.floatResize ? 'resizeFloat' : 'dock';
        gesture = { type, handle, source, panel, frame, region, rect: (frame ?? region ?? handle).getBoundingClientRect(),
            pointer: event.pointerId, x: event.clientX, y: event.clientY, moved: false };
        if (handle.tagName !== 'BUTTON') event.preventDefault();
    }

    function floatingFrame(id) {
        return [...root.querySelectorAll('.studio-floating-frame')].find(item => item.dataset.windowId === id);
    }

    function guideAt(group, x, y) {
        if (group.hidden) return null;
        return [...group.children].find(item => !item.hidden && inside(item.getBoundingClientRect(), x, y)) ?? null;
    }

    function canTarget(region) {
        const data = region.dataset;
        if (data.autoHidden) return false;
        if (gesture.frame && gesture.frame.dataset.windowId === data.windowId) return false;
        return data.dockRegion !== gesture.source || (gesture.panel && region.querySelectorAll('[role=tab]').length > 1);
    }

    function updateCross(bounds, x, y) {
        const previousGuide = crossRegion && guideAt(cross, x, y);
        if (previousGuide) return;
        const candidates = [...root.querySelectorAll(':scope > [data-dock-region]')]
            .filter(region => canTarget(region) && inside(region.getBoundingClientRect(), x, y));
        candidates.sort((a, b) => Number(b.dataset.windowLayer) - Number(a.dataset.windowLayer));
        crossRegion = candidates[0] ?? null;
        cross.hidden = !crossRegion;
        if (!crossRegion) return;
        const rect = crossRegion.getBoundingClientRect();
        cross.style.left = clamp(rect.left + rect.width / 2 - bounds.left, 68, bounds.width - 68) + 'px';
        cross.style.top = clamp(rect.top + rect.height / 2 - bounds.top, 68, bounds.height - 68) + 'px';
        cross.querySelector('[data-place=tabs]').hidden = crossRegion.dataset.dockTabs !== 'true';
    }

    function floatTarget(bounds, x, y) {
        const width = clamp(gesture.frame ? gesture.rect.width : 380, 240, bounds.width);
        const height = clamp(gesture.frame ? gesture.rect.height : 300, 140, bounds.height);
        const offset = gesture.frame ? gesture.x - gesture.rect.left : width / 2;
        return { place: 'float', target: '', index: -1, rect: {
            left: bounds.left + clamp(x - bounds.left - offset, 0, bounds.width - width),
            top: bounds.top + clamp(y - bounds.top - 12, 0, bounds.height - height), width, height
        } };
    }

    function targetAt(bounds, event) {
        const x = event.clientX, y = event.clientY;
        if (!inside(bounds, x, y)) return null;
        if (event.ctrlKey) return floatTarget(bounds, x, y);
        const edge = guideAt(global, x, y);
        if (edge) {
            const place = edge.dataset.place;
            return { place, target: 'frame', index: -1, guide: edge, rect: dockPreview(bounds, place, .28) };
        }

        updateCross(bounds, x, y);
        const local = guideAt(cross, x, y);
        if (local && crossRegion) {
            const place = local.dataset.place;
            return { place, target: crossRegion.dataset.dockRegion, index: -1, guide: local,
                rect: dockPreview(crossRegion.getBoundingClientRect(), place, .5) };
        }

        const strip = document.elementFromPoint(x, y)?.closest('[data-tab-strip]');
        if (strip && root.contains(strip) && canTarget(strip.closest('[data-dock-region]'))) {
            const buttons = [...strip.querySelectorAll('[role=tab]')].filter(tab => tab.dataset.dockPanel !== gesture.panel);
            const index = buttons.findIndex(tab => {
                const rect = tab.getBoundingClientRect();
                return x < rect.left + rect.width / 2;
            });
            return { place: 'tabs', target: strip.dataset.tabStrip, index: index < 0 ? buttons.length : index,
                rect: dockPreview(strip.closest('[data-dock-region]').getBoundingClientRect(), 'tabs', 1) };
        }

        return floatTarget(bounds, x, y);
    }

    function floatSize(event, bounds) {
        return {
            width: clamp(gesture.rect.width + event.clientX - gesture.x, 240, bounds.right - gesture.rect.left),
            height: clamp(gesture.rect.height + event.clientY - gesture.y, 140, bounds.bottom - gesture.rect.top)
        };
    }

    function move(event) {
        if (gesture?.pointer !== event.pointerId) return;
        if (!gesture.moved) {
            if (Math.hypot(event.clientX - gesture.x, event.clientY - gesture.y) < 6) return;
            gesture.moved = true;
            gesture.handle.setPointerCapture(event.pointerId);
        }
        event.preventDefault();
        const bounds = root.getBoundingClientRect();
        if (gesture.type === 'split') {
            const columns = gesture.handle.dataset.columns === 'true';
            const delta = columns ? event.clientX - gesture.x : event.clientY - gesture.y;
            gesture.handle.style.transform = columns ? 'translateX(' + delta + 'px)' : 'translateY(' + delta + 'px)';
            return;
        }
        if (gesture.type === 'resizeFloat') {
            const size = floatSize(event, bounds);
            gesture.frame.style.width = size.width + 'px';
            gesture.frame.style.height = size.height + 'px';
            return;
        }

        layer.hidden = event.ctrlKey;
        const target = targetAt(bounds, event);
        layer.hidden = false;
        layer.classList.toggle('studio-guide-float-only', event.ctrlKey);
        for (const item of layer.querySelectorAll('[data-place]'))
            item.classList.toggle('active', item === target?.guide);
        preview.hidden = !target;
        if (target) {
            const rect = target.rect;
            preview.dataset.place = target.place;
            Object.assign(preview.style, { left: rect.left - bounds.left + 'px', top: rect.top - bounds.top + 'px',
                width: rect.width + 'px', height: rect.height + 'px' });
        }
    }

    function up(event) {
        if (gesture?.pointer !== event.pointerId) return;
        if (gesture.moved) {
            suppressClick = true;
            const bounds = root.getBoundingClientRect();
            if (gesture.type === 'split') {
                const columns = gesture.handle.dataset.columns === 'true';
                const frame = gesture.handle.dataset.windowId
                    ? floatingFrame(gesture.handle.dataset.windowId) : null;
                const scope = frame?.getBoundingClientRect() ?? bounds;
                const titleHeight = frame?.querySelector('.studio-floating-title').offsetHeight ?? 0;
                const delta = columns ? (event.clientX - gesture.x) / scope.width
                    : (event.clientY - gesture.y) / (scope.height - titleHeight);
                void invoke('ResizeSplit', gesture.handle.dataset.resizeSplit, delta);
            } else if (gesture.type === 'resizeFloat') {
                const size = floatSize(event, bounds);
                void invoke('ResizeFloat', gesture.handle.dataset.floatResize, Math.round(size.width), Math.round(size.height));
            } else {
                const target = targetAt(bounds, event);
                if (target) void invoke('Drop', gesture.source, gesture.panel, target.target, target.place, target.index,
                    Math.round(target.rect.left - bounds.left), Math.round(target.rect.top - bounds.top),
                    Math.round(target.rect.width), Math.round(target.rect.height));
            }
        }
        clear();
    }

    function click(event) {
        if (!suppressClick) return;
        suppressClick = false;
        event.preventDefault();
        event.stopImmediatePropagation();
    }

    function key(event) {
        if (event.key === 'Escape' && gesture) {
            suppressClick = gesture.moved;
            clear();
            event.preventDefault();
        }
        else if (event.key === 'Escape' && root.dataset.autohideOpen && !event.target.closest('dialog[open]')) {
            void invoke('CloseHidden');
            event.preventDefault();
        }
        if (event.target.matches('[data-resize-split]') && /^(Arrow(Left|Right|Up|Down)|Home)$/.test(event.key)) event.preventDefault();
    }

    function closeOnOutsidePress(event) {
        const open = root.dataset.autohideOpen;
        if (!open || event.target.closest('.studio-auto-hide-rail, dialog[open]')) return;
        if (event.target.closest('[data-auto-hidden]')?.dataset.autoHidden !== open)
            void invoke('CloseHidden');
    }

    const listeners = [['pointerdown', down], ['pointermove', move], ['pointerup', up], ['click', click],
        ['pointercancel', clear], ['lostpointercapture', clear], ['keydown', key]];
    for (const [type, handler] of listeners) root.addEventListener(type, handler, true);
    compact.addEventListener('change', reportCompact);
    window.addEventListener('blur', clear);
    document.addEventListener('pointerdown', closeOnOutsidePress, true);
    reportCompact();
    return { detach() {
        clear();
        for (const [type, handler] of listeners) root.removeEventListener(type, handler, true);
        compact.removeEventListener('change', reportCompact);
        window.removeEventListener('blur', clear);
        document.removeEventListener('pointerdown', closeOnOutsidePress, true);
        layer.remove();
    } };
}
