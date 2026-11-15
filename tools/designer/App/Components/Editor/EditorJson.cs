// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NaCBORUI.Designer.App.Components.Editor;

internal static class EditorJson
{
    public static string Escape(string value) => value.Replace("~", "~0").Replace("/", "~1");
    public static string Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var text) ? text : node?.ToJsonString() ?? "null";
    public static string Kind(JsonNode? node) => node?.GetValueKind() switch
    {
        JsonValueKind.String => "text", JsonValueKind.Number => "number",
        JsonValueKind.True or JsonValueKind.False => "bool", JsonValueKind.Null or null => "null", _ => "complex"
    };
    public static JsonNode? Scalar(string kind, string value) => kind switch
    {
        "text" => JsonValue.Create(value), "bool" => JsonValue.Create(bool.Parse(value)),
        "number" => Number(value), "null" => null, _ => throw new FormatException("Unsupported scalar")
    };
    private static JsonNode Number(string text)
    {
        var value = JsonNode.Parse(text);
        if (value?.GetValueKind() != JsonValueKind.Number || !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
            throw new FormatException("Invalid number");
        return value;
    }
    public static string Summary(JsonNode? node, int depth = 0)
    {
        if (depth > 5) return "…";
        if (node is not JsonObject obj) return Text(node);
        if (obj.ContainsKey("literal")) return Text(obj["literal"]);
        if (obj["source"] is { } source) return Text(source) + Path(obj["path"] as JsonArray);
        if (obj["op"] is { } op && obj["args"] is JsonArray args)
            return Text(op) + "(" + string.Join(", ", args.Select(x => Summary(x, depth + 1))) + ")";
        return node.ToJsonString();
    }
    public static string Path(JsonArray? path) => path is null || path.Count == 0 ? "" : "/" + string.Join("/", path.Select(x => Escape(Text(x))));
}
