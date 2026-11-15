// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json.Nodes;
using NaCBORUI.Designer.Core.Editing;

namespace NaCBORUI.Designer.App.Components.Studio;

public sealed record StudioPropertyRow(string Label, params string[] Fields)
{
    public IReadOnlyList<string> Names => Fields;
}

public sealed record StudioPropertyEdit(string Name, JsonNode? Value, bool Unset = false);

public readonly record struct StudioPropertyValue(bool Set, JsonNode? Value)
{
    public static StudioPropertyValue Lookup(JsonObject? values, DesignerPropertyField field)
    {
        if (values is null) return default;
        if (values.TryGetPropertyValue(field.Name, out var own)) return new(true, own);
        foreach (var (name, value) in values.Reverse())
        {
            var alias = field.Aliases.FirstOrDefault(candidate => candidate.Name == name);
            if (alias is null) continue;
            if (alias.Count == 1 || value is not JsonArray) return new(true, value);
            if (value is JsonArray arguments && alias.Index < arguments.Count) return new(true, arguments[alias.Index]);
        }
        return default;
    }

    public static JsonObject Apply(JsonObject current, StudioPropertyEdit edit, IReadOnlyList<DesignerPropertyField> fields)
    {
        var field = fields.First(item => item.Name == edit.Name);
        var aliases = field.Aliases.Select(item => item.Name).Where(current.ContainsKey).ToHashSet(StringComparer.Ordinal);
        var result = (JsonObject)current.DeepClone();
        if (aliases.Count != 0)
        {
            // Expand only aliases of the edited property. Siblings retain their effective values.
            foreach (var sibling in fields.Where(item => item.Name != edit.Name && item.Aliases.Any(alias => aliases.Contains(alias.Name))))
            {
                var effective = Lookup(current, sibling);
                if (effective.Set) result[sibling.Name] = effective.Value?.DeepClone();
            }
            foreach (var alias in aliases) result.Remove(alias);
        }
        if (edit.Unset) result.Remove(edit.Name);
        else result[edit.Name] = edit.Value?.DeepClone();
        return result;
    }
}
