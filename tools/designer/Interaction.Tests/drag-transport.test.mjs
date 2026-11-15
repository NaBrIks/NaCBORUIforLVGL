// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
import assert from 'node:assert/strict';
import { installDesignerDragTransport } from '../App/wwwroot/js/designer-drag.js';

class Element {
    constructor(tag, attributes = {}, parent = null) {
        this.tag = tag; this.attributes = attributes; this.parent = parent;
        this.children = []; this.isConnected = true; this.disabled = false; this.clicks = 0;
        parent?.children.push(this);
    }
    matches(selector) {
        return selector.split(',').some(part => part.startsWith('[')
            ? Object.hasOwn(this.attributes, part.slice(1, -1)) : part === this.tag);
    }
    closest(selector) { return this.matches(selector) ? this : this.parent?.closest(selector); }
    querySelectorAll(selector) {
        return this.children.flatMap(child => [ ...(child.matches(selector) ? [child] : []), ...child.querySelectorAll(selector) ]);
    }
    querySelector(selector) { return this.querySelectorAll(selector)[0]; }
    getAttribute(name) { return this.attributes[name] ?? null; }
    setAttribute(name, value) { this.attributes[name] = value; }
    removeAttribute(name) { delete this.attributes[name]; }
    click() { if (!this.disabled) { this.clicks++; this.onClick?.(); } }
}

function fixture() {
    const listeners = new Map();
    const root = new Element('html');
    const source = new Element('tr', { 'data-designer-drag': 'binding', draggable: 'true' }, root);
    const handle = new Element('button', { 'data-designer-drag-select': '' }, source);
    const sourceText = new Element('code', {}, source);
    const zone = new Element('footer', { 'data-designer-drop': 'prompt' }, root);
    const input = new Element('textarea', {}, zone);
    const apply = new Element('button', { 'data-designer-drop-apply': '' }, zone);
    const doc = {
        documentElement: root, hit: sourceText,
        defaultView: { setTimeout, addEventListener() {}, removeEventListener() {} },
        addEventListener(name, fn) { listeners.set(name, fn); },
        removeEventListener(name) { listeners.delete(name); },
        elementFromPoint() { return this.hit; }
    };
    const dispose = installDesignerDragTransport(doc);
    async function fire(name, target, options = {}) {
        const event = { target, pointerId: 1, pointerType: 'mouse', button: 0, isPrimary: true,
            clientX: 0, clientY: 0, prevented: false, stopped: false,
            preventDefault() { this.prevented = true; },
            stopImmediatePropagation() { this.stopped = true; }, ...options };
        await listeners.get(name)?.(event);
        return event;
    }
    return { doc, source, handle, sourceText, zone, input, apply, fire, dispose, listeners };
}

let checks = 0;
{
    const f = fixture();
    f.apply.disabled = true;
    f.handle.onClick = () => setTimeout(() => { f.apply.disabled = false; }, 45);
    await f.fire('pointerdown', f.sourceText);
    f.doc.hit = f.input;
    await f.fire('pointermove', f.input, { clientX: 20 });
    await f.fire('pointerup', f.input, { clientX: 20 });
    assert.equal(f.handle.clicks, 1); assert.equal(f.apply.clicks, 1);
    assert.equal(f.doc.documentElement.getAttribute('data-designer-dragging'), null);
    checks++; f.dispose();
}
{
    const f = fixture();
    await f.fire('pointerdown', f.sourceText, { pointerType: 'touch' });
    const move = await f.fire('pointermove', f.sourceText, { pointerType: 'touch', clientY: 30 });
    await f.fire('pointerup', f.sourceText, { pointerType: 'touch', clientY: 30 });
    assert.equal(move.prevented, false); assert.equal(f.handle.clicks, 0); assert.equal(f.apply.clicks, 0);
    checks++; f.dispose();
}
{
    const f = fixture();
    f.handle.onClick = () => { f.source.isConnected = false; };
    await f.fire('pointerdown', f.handle, { pointerType: 'touch' });
    f.doc.hit = f.input;
    await f.fire('pointermove', f.input, { pointerType: 'touch', clientX: 20 });
    await f.fire('pointerup', f.input, { pointerType: 'touch', clientX: 20 });
    assert.equal(f.handle.clicks, 1); assert.equal(f.apply.clicks, 1);
    checks++; f.dispose();
}
{
    const f = fixture(); f.apply.disabled = true;
    await f.fire('pointerdown', f.sourceText);
    f.doc.hit = f.input;
    await f.fire('pointermove', f.input, { clientX: 20 });
    await f.fire('pointerup', f.input, { clientX: 20 });
    assert.equal(f.apply.clicks, 0);
    checks++; f.dispose();
}
{
    const f = fixture();
    await f.fire('pointerdown', f.sourceText);
    f.doc.hit = f.input;
    await f.fire('pointermove', f.input, { clientX: 20 });
    await f.fire('keydown', f.input, { key: 'Escape' });
    await f.fire('pointerup', f.input, { clientX: 20 });
    assert.equal(f.apply.clicks, 0);
    assert.equal((await f.fire('dragstart', f.sourceText)).prevented, true);
    checks++; f.dispose(); assert.equal(f.listeners.size, 0);
}
console.log(`Designer pointer transport checks passed: ${checks}`);
