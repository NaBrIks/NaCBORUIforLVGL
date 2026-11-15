// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json;

namespace NaCBORUI.Designer.Core.Editing;

public sealed record DesignerPropertyOption(string Label, JsonElement Value);

public sealed record DesignerPropertyAlias(string Name, int Index, int Count);

public sealed record DesignerPropertyField(
    string Name, string Label, string Kind, IReadOnlyList<DesignerPropertyOption> Options,
    double? Minimum, double? Maximum, JsonElement? DefaultValue, IReadOnlyList<DesignerPropertyAlias> Aliases,
    bool AllowDecimal = false);

public sealed record DesignerPropertyGroup(
    string Id, string Label, IReadOnlyList<DesignerPropertyField> Fields, string SectionId, string SectionLabel);

public sealed record DesignerPropertyCatalog(
    IReadOnlyList<DesignerPropertyGroup> StyleGroups,
    IReadOnlyDictionary<string, IReadOnlyList<DesignerPropertyField>> WidgetFields,
    bool IsDevice)
{
    public static DesignerPropertyCatalog Empty { get; } = new([], new Dictionary<string, IReadOnlyList<DesignerPropertyField>>(), false);

    public IReadOnlyList<DesignerPropertyField> PropertiesFor(string widget) =>
        WidgetFields.TryGetValue(widget, out var properties) ? properties : [];

    internal static DesignerPropertyCatalog FromBridge(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object
            ? value.Deserialize<DesignerPropertyCatalog>(JsonSerializerOptions.Web) ?? Empty
            : Empty;
}
