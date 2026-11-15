// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json;
using System.Text.Json.Nodes;
using NaCBORUI.Designer.Core;
using NaCBORUI.Designer.Core.Editing;

internal static class EditingTests
{
    internal const string Fixture = """
        {"format":"lvgl-project-1","manifest":{"entry":"sample/a"},"future":{"untouched":42},
         "formats":{"shared":{"parts":[{"arg":0,"kind":"number","decimals":2}," bar"]}},
         "screens":{"sample/a":{"name":"Measurements","formats":{"local":{"parts":["local"]}},
          "root":{"id":"root","type":"obj","children":[{"id":"readout","type":"label",
           "props":{"text":"--","futureProp":{"keep":true}},"presentations":[{"method":"text",
           "value":[{"source":"reading","path":["pressure"]},{"literal":23},{"literal":"normal"}],
           "format":{"op":"select","args":[{"source":"mode"},{"literal":"project:shared"},{"literal":"screen:local"}]},
           "futureRule":{"keep":true}}],"styles":[{"ref":"global-static:normal"}],"children":[]}]}}}}
        """;

    internal static async Task RunAsync()
    {
        var document = DesignerProjectDocument.FromJson(Fixture, "old");
        Check(document.Screens.Single().Name == "sample/a" && document.Screens.Single().Title == "Measurements", "Screen names remain distinct from captions");
        var nodes = document.GetTree("sample/a");
        var label = nodes.Single(node => node.Type == "label");
        Check(label.Depth == 1 && label.Path == "/screens/sample~1a/root/children/0", "Tree yields escaped stable document paths");
        var rule = label.Path + "/presentations/0";
        document.Set(rule + "/value/1", JsonNode.Parse("{\"source\":\"reading\",\"path\":[\"temperature\"]}"));
        document.Set(rule + "/format/args/0", JsonNode.Parse("{\"op\":\"eq\",\"args\":[{\"source\":\"mode\"},{\"literal\":2}]}"));
        Check(document.Read(rule + "/format/args/2/literal")!.GetValue<string>() == "screen:local" &&
            document.Read(rule + "/futureRule/keep")!.GetValue<bool>() &&
            document.Read("/future/untouched")!.GetValue<int>() == 42 &&
            document.Read(label.Path + "/props/futureProp/keep")!.GetValue<bool>(), "Editing arguments and nested conditions preserves fallback and unknown fields");
        Check(document.GetFormats("sample/a").Select(format => format.Reference).SequenceEqual(["project:shared", "screen:local"]), "Format references retain explicit project/screen scopes");
        var detached = document.Read(rule)!.AsObject();
        detached["method"] = "changed";
        Check(document.Read(rule + "/method")!.GetValue<string>() == "text", "Read snapshots cannot accidentally mutate the working document");
        var generation = document.Generation;
        document.Set(rule + "/method", JsonValue.Create("text"));
        Check(document.Generation == generation && document.IsDirty, "Unchanged edit does not create another generation");
        try { document.Set(label.Path + "/children/1", new JsonObject()); throw new Exception("Invalid array index accepted"); }
        catch (ArgumentException) { }
        Check(document.Generation == generation, "Rejected edit retains the previous document generation");
        document.Set(label.Path + "/props/text", JsonValue.Create("edited"));
        document.MarkSaved("saved", generation);
        Check(document.IsDirty, "Edits made after a save snapshot remain dirty");

        var parallelDocument = DesignerProjectDocument.FromJson(Fixture);
        await Task.WhenAll(Task.Run(() =>
        {
            for (var index = 1; index <= 1000; index++) parallelDocument.Set("/future/untouched", JsonValue.Create(index));
        }), Task.Run(() =>
        {
            for (var index = 0; index < 1000; index++)
            {
                var snapshot = parallelDocument.CaptureSnapshot();
                if (snapshot.Generation > 0 && snapshot.Project["future"]?["untouched"]?.GetValue<int>() != snapshot.Generation)
                    throw new InvalidOperationException("Snapshot and generation came from different edits.");
            }
        }));
        Check(parallelDocument.Generation == 1000, "Background transport snapshots are atomic with UI edits");

        var bridge = new EditorFixtureBridge();
        await using var session = new DesignerSession(new DesignerOptions
        {
            ConnectionMode = DesignerConnectionMode.DirectApi,
            DeviceOrigin = "http://device.example.test:5300"
        }, directBridge: bridge);
        await session.ConnectAsync();
        Check(session.SupportsProjectEditing, "Editor operations are gated by the discovered target catalog");
        var properties = session.EditorProperties;
        Check(properties.IsDevice && properties.StyleGroups.Single().Fields.Single().Options.Single().Value.GetInt32() == 2 &&
            properties.PropertiesFor("label").Single().Name == "text" && properties.PropertiesFor("missing").Count == 0,
            "The connected editor catalog preserves numeric enum values and per-widget properties");
        var loaded = await session.ReadEditorProjectAsync();
        Check(loaded.Revision == "read-revision" && !loaded.IsDirty, "Editor reads project and storage revision through the existing tool");
        loaded.Set("/future/untouched", JsonValue.Create(43));
        await session.ValidateEditorProjectAsync(loaded);
        await session.PreviewEditorProjectAsync(loaded, "sample/a");
        Check(loaded.IsDirty && bridge.Calls.All(call => call.Name != "save_project"), "Validation and preview never save or clear local edits");
        bridge.RejectValidation = true;
        try { await session.ValidateEditorProjectAsync(loaded); throw new Exception("Invalid project accepted"); }
        catch (InvalidOperationException error) when (error.Message == "invalid_condition") { }
        Check(loaded.Read("/future/untouched")!.GetValue<int>() == 43 && loaded.IsDirty, "Codec validation errors preserve the working document");
        await session.SaveEditorProjectAsync(loaded);
        var saved = bridge.Calls.Last(call => call.Name == "save_project").Arguments;
        Check(saved["revision"]!.GetValue<string>() == "latest-revision" && saved["refresh"]!.GetValue<bool>() == false &&
            loaded.Revision == "committed-revision" && !loaded.IsDirty, "Explicit save uses current target revision without merging or refreshing display");
    }

    private static void Check(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException("FAIL: " + message);
        Console.WriteLine("PASS: " + message);
    }

    private sealed class EditorFixtureBridge : IDesignerDirectBridge
    {
        public bool RejectValidation { get; set; }
        public List<(string Name, JsonObject Arguments)> Calls { get; } = [];
        public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<string> ConnectAsync(string requestJson, CancellationToken cancellationToken) => Task.FromResult(JsonSerializer.Serialize(new
        {
            tools = new[] { "read_project", "get_project_status", "validate_document", "preview_project", "save_project" }.Select(name => new
            {
                name, description = "Editor fixture", inputSchema = new { type = "object", properties = new { } },
                annotations = new { readOnlyHint = name != "save_project" && name != "preview_project" }
            }), device = new { }, instructions = "Use actual project tools.",
            editorProperties = JsonNode.Parse("""
                {"isDevice":true,"styleGroups":[{"id":"layout","label":"Layout","sectionId":"layout","sectionLabel":"Layout",
                 "fields":[{"name":"layout","label":"Layout","kind":"enum","options":[{"label":"LV_LAYOUT_GRID","value":2}],"aliases":[]}]}],
                 "widgetFields":{"label":[{"name":"text","label":"Text","kind":"text","options":[],"aliases":[]}]}}
                """)
        }));
        public Task<string> ExecuteAsync(string operationId, string name, string argumentsJson, CancellationToken cancellationToken)
        {
            Calls.Add((name, JsonNode.Parse(argumentsJson)!.AsObject()));
            var error = name == "validate_document" && RejectValidation;
            var response = name switch
            {
                "read_project" => new JsonObject { ["project"] = JsonNode.Parse(Fixture), ["revision"] = "read-revision" },
                "get_project_status" => JsonNode.Parse("{\"project\":{\"revision\":\"latest-revision\"}}"),
                "save_project" => JsonNode.Parse("{\"saved\":true,\"revision\":\"committed-revision\"}"),
                _ => JsonNode.Parse("{\"ok\":true}")
            };
            return Task.FromResult(JsonSerializer.Serialize(new
            {
                isError = error, content = new[] { new { type = "text", text = error ? "invalid_condition" : response!.ToJsonString() } }
            }));
        }
        public ValueTask DisconnectAsync() => ValueTask.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
