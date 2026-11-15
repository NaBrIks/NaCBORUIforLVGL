// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
import assert from 'node:assert/strict';
import test from 'node:test';
import { designerPropertyCatalog } from './property-catalog.js';
import { offlineCapabilities } from '../../../packages/screen-codec/capabilities.js';

test('the inspector uses target layouts, installed fonts and supported setters', () => {
    const target = {
        ...offlineCapabilities(),
        source: 'device',
        layouts: [1, 42],
        resources: [
            { name: 'controller_font', type: 'const lv_font_t *' },
            { name: 'controller_logo', type: 'const void *' }
        ]
    };
    target.style = { ...target.style, methods: target.style.methods.filter(method => method.alias !== 'bg_color') };

    const catalog = designerPropertyCatalog(target);
    const fields = catalog.styleGroups.flatMap(group => group.fields);
    const field = name => fields.find(field => field.name === name);

    assert.equal(catalog.isDevice, true);
    assert.deepEqual(field('layout').options.map(option => option.value), [0, 1, 42]);
    assert.deepEqual(field('text_font').options.map(option => option.value), ['controller_font']);
    assert.equal(field('bg_color'), undefined);
    assert.deepEqual(field('width').aliases.find(alias => alias.name === 'size'), { name: 'size', index: 0, count: 2 });
    assert.deepEqual(field('pad_right').aliases.find(alias => alias.name === 'pad_all'), { name: 'pad_all', index: 1, count: 1 });
    assert.equal(field('width').kind, 'coordinate');
    assert.equal(field('grid_column_dsc_array').kind, 'grid');
    assert.equal(catalog.widgetFields.label.find(field => field.name === 'long_mode').options[4].label, 'LV_LABEL_LONG_MODE_CLIP');
});

test('offline and display-only metadata do not supply an installed font list', () => {
    const offline = designerPropertyCatalog(offlineCapabilities());
    const field = offline.styleGroups.flatMap(group => group.fields).find(field => field.name === 'text_font');
    assert.equal(offline.isDevice, false);
    assert.deepEqual(field.options, []);
    assert.equal(field.defaultValue, undefined);
    assert.equal(designerPropertyCatalog({ display: { width: 800, height: 480 } }), null);
});
