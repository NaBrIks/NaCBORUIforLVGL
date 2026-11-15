// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
import { editorGroups, editorSections } from '../../../frontend/src/editor-schema.js';
import { defaultValue, kind } from '../../../frontend/src/style-model.js';
import { widgetEnumerations } from '../../../packages/document-io/ui-reference.js';
import { widgetCatalog } from '../../../packages/screen-codec/widget-catalog.js';
import { defaultParameter, methodSchema } from '../../../packages/screen-codec/parameter-schema.js';
import { numericLimits } from '../../../packages/style-codec/values.js';

// Only UI descriptors cross the WebView boundary. The codecs keep authority over values.
export function designerPropertyCatalog(capabilities) {
    if (!capabilities?.style || !Array.isArray(capabilities.availableWidgets)) return null;

    const { style, resources, availableWidgets } = capabilities;
    const styleMethods = style.methods.filter(method => !method.retired);
    const singleMethods = new Map(styleMethods.filter(method => method.properties.length === 1)
        .map(method => [method.alias, method]));
    const resourcesByType = new Map();
    for (const { type, name } of resources) {
        const names = resourcesByType.get(type) ?? new Set();
        names.add(name);
        resourcesByType.set(type, names);
    }
    const resourceOptions = type => [...(resourcesByType.get(type) ?? [])].sort()
        .map(name => ({ label: name, value: name }));

    const fields = new Map();
    for (const group of editorGroups) {
        for (const field of group.fields) {
            const method = singleMethods.get(field.name);
            if (method) fields.set(field.name, describeStyleField(field, method));
        }
    }

    return {
        isDevice: !capabilities.source?.startsWith('offline'),
        styleGroups: editorSections.flatMap(section => section.ids.map(id => {
            const group = editorGroups.find(group => group.id === id);
            return {
                id,
                label: group.name,
                sectionId: section.id,
                sectionLabel: section.name,
                fields: group.fields.map(field => fields.get(field.name)).filter(Boolean)
            };
        })).filter(group => group.fields.length > 0),
        widgetFields: Object.fromEntries(widgetCatalog(capabilities)
            .filter(widget => !widget.retired && availableWidgets.includes(widget.id))
            .map(widget => [widget.name, widget.methods.filter(method => !method.retired)
                .map(method => describeWidgetField(widget, method))]))
    };

    function describeStyleField(field, method) {
        const name = field.name;
        const type = method.parameters[0];
        const rule = style.valueRules.properties[name] ?? {};
        const isCoordinate = style.valueRules.dimension.properties.includes(name);
        const isGrid = style.valueRules.grid.properties.includes(name);
        let fieldKind = kind(method);
        let options = [];
        let value = defaultValue(method);
        let [minimum, maximum] = numericLimits(type);
        if (name === 'layout') {
            fieldKind = 'enum';
            const labels = new Map(Object.entries(rule.symbols).map(([label, value]) => [value, label]));
            options = [...new Set([0, ...(capabilities.layouts ?? [])])]
                .map(value => ({ label: labels.get(value) ?? `ID ${value}`, value }));
            value = options[0]?.value;
        } else if (isCoordinate) {
            fieldKind = 'coordinate';
            maximum = style.valueRules.dimension.coordMax;
            minimum = -maximum;
        } else if (isGrid) {
            fieldKind = 'grid';
            options = resourceOptions(type);
            minimum = 0;
            maximum = style.valueRules.grid.maxPixels;
            value = [{ fr: 1 }];
        } else if (fieldKind === 'font' || fieldKind === 'resource') {
            options = resourceOptions(type);
            value = options[0]?.value;
        } else if (fieldKind === 'enum' || fieldKind === 'flags') {
            options = enumOptions(rule.symbols ?? style.enums[type], rule.values);
            value = options[0]?.value;
        }
        const aliases = styleMethods.flatMap(alias => {
            const index = alias.properties.indexOf(name);
            if (index < 0) return [];
            return [...new Set([alias.alias, alias.name])].filter(key => key !== name)
                .map(key => ({ name: key, index, count: alias.parameters.length }));
        });
        return {
            name, label: field.label, kind: fieldKind, options, aliases,
            minimum: rule.min ?? minimum, maximum: rule.max ?? maximum, defaultValue: value
        };
    }

    function describeWidgetField(widget, method) {
        const schema = methodSchema(method);
        const type = schema.type;
        const flags = type === 'lv_obj_flag_t' || type === 'lv_state_t';
        const symbols = widgetEnumerations[type];
        let options = [];
        let fieldKind;
        if (symbols || schema.values) {
            fieldKind = flags ? 'flags' : 'enum';
            options = enumOptions(symbols, schema.values, schema.labels);
        } else if (type === 'bool') {
            fieldKind = 'boolean';
        } else if (type === 'text' && method.alias !== 'options') {
            fieldKind = 'text';
        } else if (type === 'resource') {
            fieldKind = 'resource';
            options = resourceOptions('const void *');
        } else if (type === 'number' || /^(?:u?int\d+_t|lv_.*_t)$/.test(type)) {
            fieldKind = 'number';
        } else {
            fieldKind = 'complex';
        }
        const [minimum, maximum] = numericLimits(type);
        return {
            name: method.alias, label: schema.title ?? method.alias, kind: fieldKind, options, aliases: [],
            minimum: schema.min ?? (type === 'number' ? null : minimum),
            maximum: schema.max ?? (type === 'number' ? null : maximum),
            defaultValue: widget.defaults?.[method.alias] ?? (fieldKind === 'resource'
                ? options[0]?.value : options[0]?.value ?? defaultParameter(schema)),
            allowDecimal: type === 'number'
        };
    }
}

function enumOptions(symbols, values, labels) {
    if (values) {
        return values.map((value, index) => ({
            value,
            label: labels?.[index] ?? Object.keys(symbols ?? {}).find(key => symbols[key] === value) ?? String(value)
        }));
    }
    const options = new Map();
    for (const [label, value] of Object.entries(symbols ?? {})) {
        if (!options.has(value)) options.set(value, { label, value });
    }
    return [...options.values()];
}
