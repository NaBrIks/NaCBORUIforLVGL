// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NaCBORUI.Designer.Core.Editing;

public sealed record DesignerScreen(string Name, string Title);
public sealed record DesignerTreeNode(string Path, string Id, string Type, string Label, int Depth);
public sealed record DesignerFormatReference(string Reference, string Scope, string Name, JsonObject Definition);

/// <summary>One editable JSON document. The shared JavaScript codec remains the contract validator.</summary>
public sealed class DesignerProjectDocument
{
    private readonly object _gate = new();
    private long _savedGeneration;
    private DesignerProjectDocument(JsonObject project, string revision)
    {
        Project = project;
        Revision = revision;
    }

    /// <summary>Read-only by convention. Use Set/Remove to publish edits and preserve unrelated fields.</summary>
    public JsonObject Project { get; }
    public string Revision { get; private set; }
    public long Generation { get; private set; }
    public bool IsDirty => Generation != _savedGeneration;

    public static DesignerProjectDocument FromJson(string json, string revision = "")
    {
        if (json.Length > 8_388_608) throw new ArgumentException("Project exceeds the editor document limit.", nameof(json));
        var project = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { MaxDepth = 128 }) as JsonObject
            ?? throw new ArgumentException("Project must be a JSON object.", nameof(json));
        if (project["screens"] is not JsonObject) throw new ArgumentException("Project screens must be an object.", nameof(json));
        return new(project, revision);
    }

    public IReadOnlyList<DesignerScreen> Screens => Project["screens"]!.AsObject()
        .Where(entry => entry.Value is JsonObject)
        .Select(entry => new DesignerScreen(entry.Key, Text(entry.Value?["name"]) is { Length: > 0 } title ? title : entry.Key))
        .ToArray();

    public IReadOnlyList<DesignerTreeNode> GetTree(string screen)
    {
        var path = "/screens/" + EscapePointer(screen) + "/root";
        var nodes = new List<DesignerTreeNode>();
        Visit(Resolve(path) as JsonObject, path, 0);
        return nodes;

        void Visit(JsonObject? node, string pointer, int depth)
        {
            if (node is null) return;
            if (depth > 96 || nodes.Count >= 16_384) throw new InvalidOperationException("The document tree exceeds editor limits.");
            var id = Text(node["id"]);
            var type = Text(node["type"]);
            var label = Text(node["name"]);
            if (label.Length == 0) label = Text((node["props"] as JsonObject)?["text"]);
            if (label.Length == 0) label = type;
            nodes.Add(new(pointer, id, type, label, depth));
            if (node["children"] is JsonArray children)
                for (var index = 0; index < children.Count; index++)
                    Visit(children[index] as JsonObject, pointer + "/children/" + index.ToString(CultureInfo.InvariantCulture), depth + 1);
        }
    }

    public IReadOnlyList<DesignerFormatReference> GetFormats(string screen)
    {
        var formats = new List<DesignerFormatReference>();
        Add("project", Project["formats"] as JsonObject);
        Add("screen", Resolve("/screens/" + EscapePointer(screen) + "/formats") as JsonObject);
        return formats;

        void Add(string scope, JsonObject? definitions)
        {
            if (definitions is null) return;
            foreach (var (name, value) in definitions)
                if (value is JsonObject definition)
                    formats.Add(new(scope + ":" + name, scope, name, (JsonObject)definition.DeepClone()));
        }
    }

    public JsonNode? Read(string pointer) => Resolve(pointer)?.DeepClone();

    /// <summary>Owns a consistent copy for background validation/transport while UI edits continue.</summary>
    public (JsonObject Project, long Generation) CaptureSnapshot()
    {
        lock (_gate) return ((JsonObject)Project.DeepClone(), Generation);
    }

    public void Set(string pointer, JsonNode? value)
    {
        lock (_gate) SetValue(pointer, value);
    }

    private void SetValue(string pointer, JsonNode? value)
    {
        var (parent, key) = Parent(pointer);
        var replacement = value?.DeepClone();
        switch (parent)
        {
            case JsonObject obj:
                if (obj.TryGetPropertyValue(key, out var old) && JsonNode.DeepEquals(old, replacement)) return;
                obj[key] = replacement;
                break;
            case JsonArray array:
                var index = ArrayIndex(key, array.Count, allowEnd: true);
                if (index == array.Count) array.Add(replacement);
                else
                {
                    if (JsonNode.DeepEquals(array[index], replacement)) return;
                    array[index] = replacement;
                }
                break;
            default: throw new InvalidOperationException("The edited value has no object or array parent.");
        }
        Generation++;
    }

    public void Remove(string pointer)
    {
        lock (_gate) RemoveValue(pointer);
    }

    private void RemoveValue(string pointer)
    {
        var (parent, key) = Parent(pointer);
        switch (parent)
        {
            case JsonObject obj:
                if (!obj.Remove(key)) return;
                break;
            case JsonArray array: array.RemoveAt(ArrayIndex(key, array.Count, allowEnd: false)); break;
            default: throw new InvalidOperationException("The edited value has no object or array parent.");
        }
        Generation++;
    }

    public void MarkSaved(string revision, long generation)
    {
        lock (_gate)
        {
            Revision = revision;
            _savedGeneration = generation;
        }
    }

    public static string EscapePointer(string value) => value.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private JsonNode? Resolve(string pointer)
    {
        JsonNode? current = Project;
        foreach (var token in Tokens(pointer))
        {
            current = current switch
            {
                JsonObject obj => obj[token],
                JsonArray array => array[ArrayIndex(token, array.Count, allowEnd: false)],
                null => null,
                _ => throw new InvalidOperationException("The JSON pointer crosses a scalar value.")
            };
        }
        return current;
    }

    private (JsonNode Parent, string Key) Parent(string pointer)
    {
        var tokens = Tokens(pointer);
        if (tokens.Length == 0) throw new ArgumentException("Replace individual project values, not the project root.", nameof(pointer));
        var split = pointer.LastIndexOf('/');
        return (Resolve(pointer[..split]) ?? throw new InvalidOperationException("The edited parent no longer exists."), tokens[^1]);
    }

    private static string[] Tokens(string pointer)
    {
        if (pointer.Length == 0) return [];
        if (pointer[0] != '/') throw new ArgumentException("Expected an absolute JSON pointer.", nameof(pointer));
        return pointer[1..].Split('/').Select(token => token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)).ToArray();
    }

    private static int ArrayIndex(string token, int count, bool allowEnd)
    {
        if (allowEnd && token == "-") return count;
        if (!int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index < 0 ||
            index >= count + (allowEnd ? 1 : 0)) throw new ArgumentException("The JSON array index is outside its bounds.");
        return index;
    }

    private static string Text(JsonNode? value) => value is JsonValue scalar && scalar.TryGetValue<string>(out var text) ? text : string.Empty;
}
