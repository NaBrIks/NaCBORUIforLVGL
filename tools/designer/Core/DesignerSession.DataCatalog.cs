// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json;
using SPLA.Domain.Models;

namespace NaCBORUI.Designer.Core;

public sealed record DesignerDataEntry(string Name, string Group, string Title, string Description,
    string Type, string Unit, bool Writable, bool IsAction);

public sealed record DesignerDataCatalog(long Revision, IReadOnlyList<DesignerDataEntry> Entries);
public sealed record DesignerDataField(string Path, string Type, string Unit, string Description);

public sealed partial class DesignerSession
{
    public bool SupportsDataCatalog => IsConnected && HasRemoteTool("get_data_catalog");

    public async Task<DesignerDataCatalog?> ReadDataCatalogAsync(long? knownRevision, CancellationToken token)
    {
        if (!SupportsDataCatalog || _activeToolHost is not { } host)
            throw new InvalidOperationException("The target does not expose a data catalog.");
        long? revision = null;

        async Task<JsonElement> ReadPage(string kind, int offset, int limit)
        {
            var arguments = JsonSerializer.Serialize(new { kind, offset, limit, maxBytes = 4096, catalogRevision = revision ?? 0 });
            var result = await host.ExecuteToolAsync(AgentMode.Edit, host.NameFor("get_data_catalog"), arguments, token);
            if (result.IsError) throw new InvalidOperationException(result.TextContent);
            using var page = JsonDocument.Parse(result.TextContent);
            var root = page.RootElement;
            var current = root.GetProperty("catalogRevision").GetInt64();
            if (revision.HasValue && revision != current)
                throw new InvalidOperationException("The data catalog changed during the read.");
            revision = current;
            return root.Clone();
        }

        async Task ReadPages(string kind, JsonElement page, Action<JsonElement> accept)
        {
            for (var pages = 0; pages < 128; pages++)
            {
                foreach (var item in page.GetProperty("items").EnumerateArray()) accept(item);
                if (page.GetProperty("nextOffset").ValueKind == JsonValueKind.Null) return;
                var next = page.GetProperty("nextOffset").GetInt32();
                if (next <= page.GetProperty("offset").GetInt32())
                    throw new InvalidOperationException("The data catalog pagination did not advance.");
                page = await ReadPage(kind, next, 32);
            }
            throw new InvalidOperationException("The data catalog exceeded the page limit.");
        }

        var probe = await ReadPage("groups", 0, 1);
        if (knownRevision == revision) return null;
        var groups = new Dictionary<string, (string Title, string Parent)>(StringComparer.Ordinal);
        await ReadPages("groups", probe, item =>
        {
            var name = CatalogText(item, "name");
            var title = CatalogText(item, "title");
            groups.Add(name, (title.Length > 0 ? title : name, CatalogText(item, "parent")));
        });
        string GroupPath(string group)
        {
            var parts = new Stack<string>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            while (group.Length > 0 && visited.Add(group))
            {
                if (!groups.TryGetValue(group, out var entry)) { parts.Push(group); break; }
                parts.Push(entry.Title);
                group = entry.Parent;
            }
            return string.Join(" / ", parts);
        }

        var entries = new List<DesignerDataEntry>();
        foreach (var kind in new[] { "sources", "actions" })
        {
            await ReadPages(kind, await ReadPage(kind, 0, 32), item =>
                entries.Add(new(CatalogText(item, "name"), GroupPath(CatalogText(item, "group")),
                    CatalogText(item, "title"), CatalogText(item, "description"), CatalogText(item, "type"),
                    CatalogText(item, "unit"), item.TryGetProperty("writable", out var writable) &&
                    writable.ValueKind == JsonValueKind.True, kind == "actions")));
        }
        return new DesignerDataCatalog(revision!.Value, entries);
    }

    private static string CatalogText(JsonElement item, string key) =>
        item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;

    public async Task<IReadOnlyList<DesignerDataField>> ReadDataFieldsAsync(string name, string path, long revision, CancellationToken token)
    {
        if (!SupportsDataCatalog || _activeToolHost is not { } host)
            throw new InvalidOperationException("The target does not expose a data catalog.");
        var fields = new List<DesignerDataField>();
        var offset = 0;
        for (var pages = 0; pages < 32; pages++)
        {
            var arguments = JsonSerializer.Serialize(new
            {
                kind = "fields", name, path, offset, limit = 32, maxBytes = 4096, catalogRevision = revision
            });
            var result = await host.ExecuteToolAsync(AgentMode.Edit, host.NameFor("get_data_catalog"), arguments, token);
            if (result.IsError) throw new InvalidOperationException(result.TextContent);
            using var page = JsonDocument.Parse(result.TextContent);
            var root = page.RootElement;
            if (root.GetProperty("catalogRevision").GetInt64() != revision)
                throw new InvalidOperationException("The data catalog changed during the read.");
            foreach (var item in root.GetProperty("items").EnumerateArray())
                fields.Add(new(CatalogText(item, "path"), CatalogText(item, "type"),
                    CatalogText(item, "unit"), CatalogText(item, "description")));
            var next = root.GetProperty("nextOffset");
            if (next.ValueKind == JsonValueKind.Null) return fields;
            var nextOffset = next.GetInt32();
            if (nextOffset <= offset) throw new InvalidOperationException("The data catalog pagination did not advance.");
            offset = nextOffset;
        }
        throw new InvalidOperationException("The data fields exceeded the page limit.");
    }
}
