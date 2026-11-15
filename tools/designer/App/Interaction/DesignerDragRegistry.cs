// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json.Nodes;
using System.Globalization;
using NaCBORUI.Designer.Core;

namespace NaCBORUI.Designer.App.Interaction;

public enum DesignerDragKind { Binding }
public enum DesignerDropTarget { Prompt, PresentationArgument }
public enum DesignerDropCommandKind { InsertPromptReference, AssignBinding }
public enum DesignerDropStatus
{
    Allowed, NoReference, WrongConnection, RemovedSource, StaleCatalog,
    IncompatibleType, UnsupportedTarget
}

public sealed record DesignerDragReference(DesignerDragKind Kind, string Source, string Path,
    string ValueType, string ConnectionId, long CatalogRevision);

public sealed record DesignerDropRule(DesignerDragKind Source, DesignerDropTarget Target,
    DesignerDropCommandKind Command, bool CheckValueType);

public sealed record DesignerDropCommand(DesignerDropCommandKind Kind, DesignerDragReference Reference,
    JsonObject BindingExpression, string PromptText);

/// <summary>
/// One registry per Designer workspace. Pointer drag and select-then-apply share
/// the same reference, compatibility rules and command dispatch. It never edits
/// project state, sends prompts or accesses the network itself.
/// </summary>
public sealed class DesignerDragRegistry
{
    // Add supported routes here, never in individual source/target components.
    public static IReadOnlyList<DesignerDropRule> Rules { get; } = Array.AsReadOnly<DesignerDropRule>(
    [
        new(DesignerDragKind.Binding, DesignerDropTarget.Prompt,
            DesignerDropCommandKind.InsertPromptReference, false),
        new(DesignerDragKind.Binding, DesignerDropTarget.PresentationArgument,
            DesignerDropCommandKind.AssignBinding, true)
    ]);

    private string? _catalogConnection;
    private long _catalogRevision;
    private Dictionary<string, DesignerDataEntry> _sources = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Source, string Path), string> _fieldTypes = new();
    public DesignerDragReference? Pending { get; private set; }
    public event Action? Changed;

    public void SetCatalog(string connectionId, DesignerDataCatalog catalog)
    {
        if (_catalogConnection != connectionId || _catalogRevision != catalog.Revision)
            _fieldTypes.Clear();
        _catalogConnection = connectionId;
        _catalogRevision = catalog.Revision;
        _sources = catalog.Entries.Where(entry => !entry.IsAction)
            .ToDictionary(entry => entry.Name, StringComparer.Ordinal);
        Changed?.Invoke();
    }

    public void SetFields(string source, IReadOnlyList<DesignerDataField> fields,
        string connectionId, long catalogRevision)
    {
        if (_catalogConnection != connectionId || _catalogRevision != catalogRevision ||
            !_sources.ContainsKey(source)) return;
        foreach (var field in fields) _fieldTypes[(source, field.Path)] = field.Type;
    }

    /// <param name="path">An RFC 6901 JSON pointer as advertised by the data catalog.</param>
    public bool BeginBinding(string source, string path, string valueType, string connectionId,
        long catalogRevision)
    {
        if (string.IsNullOrEmpty(connectionId) || string.IsNullOrEmpty(source) ||
            connectionId != _catalogConnection || catalogRevision != _catalogRevision ||
            !_sources.ContainsKey(source) || !TryReadPath(source, path, out _))
        {
            Clear();
            return false;
        }
        Pending = new(DesignerDragKind.Binding, source, path, valueType, connectionId, catalogRevision);
        Changed?.Invoke();
        return true;
    }

    public void Clear()
    {
        if (Pending is null) return;
        Pending = null;
        Changed?.Invoke();
    }

    public DesignerDropStatus GetDropStatus(DesignerDropTarget target, string connectionId,
        string? expectedType = null)
    {
        if (Pending is not { } reference) return DesignerDropStatus.NoReference;
        var rule = Rules.FirstOrDefault(item => item.Source == reference.Kind && item.Target == target);
        if (rule is null) return DesignerDropStatus.UnsupportedTarget;
        if (reference.ConnectionId != connectionId || _catalogConnection != connectionId)
            return DesignerDropStatus.WrongConnection;
        if (!_sources.ContainsKey(reference.Source)) return DesignerDropStatus.RemovedSource;
        if (reference.CatalogRevision != _catalogRevision) return DesignerDropStatus.StaleCatalog;
        if (rule.CheckValueType && !TypesCompatible(reference.ValueType, expectedType))
            return DesignerDropStatus.IncompatibleType;
        return DesignerDropStatus.Allowed;
    }

    public bool CanDrop(DesignerDropTarget target, string connectionId, string? expectedType = null) =>
        GetDropStatus(target, connectionId, expectedType) == DesignerDropStatus.Allowed;

    public DesignerDropCommand? CreateDrop(DesignerDropTarget target, string connectionId,
        string? expectedType = null)
    {
        if (!CanDrop(target, connectionId, expectedType) || Pending is not { } reference) return null;
        var rule = Rules.First(item => item.Source == reference.Kind && item.Target == target);
        var expression = new JsonObject { ["source"] = reference.Source };
        if (!TryReadPath(reference.Source, reference.Path, out var path)) return null;
        if (path.Count > 0) expression["path"] = path;
        return new(rule.Command, reference, expression, expression.ToJsonString());
    }

    public async Task<bool> DropAsync(DesignerDropTarget target, string connectionId,
        Func<DesignerDropCommand, Task> execute, string? expectedType = null)
    {
        var command = CreateDrop(target, connectionId, expectedType);
        if (command is null) return false;
        await execute(command);
        if (ReferenceEquals(Pending, command.Reference)) Clear();
        return true;
    }

    private static bool TypesCompatible(string actual, string? expected)
    {
        if (string.IsNullOrWhiteSpace(expected) || expected is "any" or "unknown") return true;
        return NormalizeType(actual) == NormalizeType(expected);
    }

    private static string NormalizeType(string value) => value.ToLowerInvariant() switch
    {
        "int" or "uint" or "int32" or "uint32" or "int64" or "uint64" or "integer" or
        "float" or "float32" or "float64" or "double" or "number" => "number",
        "bool" or "boolean" => "boolean",
        "text" or "string" => "string",
        var other => other
    };

    private bool TryReadPath(string source, string pointer, out JsonArray path)
    {
        path = [];
        if (pointer.Length == 0) return true;
        if (pointer[0] != '/' || pointer.Length > 4096) return false;
        var parentPointer = "";
        foreach (var part in pointer[1..].Split('/'))
        {
            for (var index = 0; index < part.Length; index++)
            {
                if (part[index] != '~') continue;
                if (++index == part.Length || part[index] is not ('0' or '1')) return false;
            }
            var decoded = part.Replace("~1", "/", StringComparison.Ordinal)
                .Replace("~0", "~", StringComparison.Ordinal);
            var parentType = parentPointer.Length == 0 ? _sources[source].Type :
                _fieldTypes.GetValueOrDefault((source, parentPointer));
            if (parentType == "array")
            {
                if (!int.TryParse(decoded, NumberStyles.None, CultureInfo.InvariantCulture, out var arrayIndex))
                    return false;
                path.Add(arrayIndex);
            }
            else
            {
                // A numeric-looking object key stays a string. Missing parent metadata
                // must not guess whether the segment is an object key or array index.
                if (parentType is null && int.TryParse(decoded, out _)) return false;
                path.Add(decoded);
            }
            parentPointer += "/" + part;
        }
        return true;
    }
}
