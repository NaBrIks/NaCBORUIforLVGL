// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json.Nodes;
using NaCBORUI.Designer.Core.Editing;

namespace NaCBORUI.Designer.Core;

public sealed partial class DesignerSession
{
    public DesignerPropertyCatalog EditorProperties => _directTools is { IsConnected: true } direct
        ? direct.EditorProperties : DesignerPropertyCatalog.Empty;

    public bool SupportsProjectEditing => _activeToolHost is { IsConnected: true } host &&
        new[] { "read_project", "get_project_status", "validate_document", "preview_project", "save_project" }
            .All(name => Tools.Any(tool => tool.Function.Name == host.NameFor(name)));

    public async Task<DesignerProjectDocument> ReadEditorProjectAsync(CancellationToken token = default)
    {
        var response = await EditorToolAsync("read_project", new JsonObject(), token);
        return DesignerProjectDocument.FromJson(response["project"]?.ToJsonString()
            ?? throw new InvalidOperationException("Target did not return an editable project."),
            response["revision"]?.GetValue<string>() ?? "");
    }

    public async Task ValidateEditorProjectAsync(DesignerProjectDocument document, CancellationToken token = default)
    {
        await EditorToolAsync("validate_document", new JsonObject
        {
            ["kind"] = "project", ["document"] = document.CaptureSnapshot().Project
        }, token);
    }

    public async Task PreviewEditorProjectAsync(DesignerProjectDocument document, string screen, CancellationToken token = default)
    {
        await EditorToolAsync("preview_project", new JsonObject
        {
            ["project"] = document.CaptureSnapshot().Project, ["screen"] = screen
        }, token);
    }

    /// <summary>Explicit last-writer save. Read the current revision required by the existing target protocol.</summary>
    public async Task SaveEditorProjectAsync(DesignerProjectDocument document, CancellationToken token = default)
    {
        var target = _activeToolHost;
        var (project, generation) = document.CaptureSnapshot();
        var status = await EditorToolAsync("get_project_status", new JsonObject(), token);
        if (!ReferenceEquals(target, _activeToolHost)) throw new OperationCanceledException("The target connection changed.");
        var revision = status["project"]?["revision"]?.GetValue<string>()
            ?? throw new InvalidOperationException("Target did not return its project revision.");
        var saved = await EditorToolAsync("save_project", new JsonObject
        {
            ["project"] = project, ["revision"] = revision, ["refresh"] = false
        }, token);
        if (saved["saved"]?.GetValue<bool>() != true)
            throw new InvalidOperationException("Target did not confirm the project save.");
        document.MarkSaved(saved["revision"]?.GetValue<string>() ?? revision, generation);
    }

    private async Task<JsonObject> EditorToolAsync(string name, JsonObject arguments, CancellationToken token)
    {
        var target = _activeToolHost;
        var result = await InvokeToolAsync(name, arguments.ToJsonString(), token);
        token.ThrowIfCancellationRequested();
        if (!ReferenceEquals(target, _activeToolHost)) throw new OperationCanceledException("The target connection changed.");
        if (result.IsError) throw new InvalidOperationException(result.TextContent);
        return JsonNode.Parse(result.TextContent) as JsonObject
            ?? throw new InvalidOperationException("Target returned an invalid editor result.");
    }
}
