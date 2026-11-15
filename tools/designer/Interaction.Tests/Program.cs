// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using NaCBORUI.Designer.App.Interaction;
using NaCBORUI.Designer.Core;

var checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
    checks++;
}

DesignerDataEntry Entry(string name, string type, bool action = false) =>
    new(name, "", name, "", type, "", false, action);
var catalog = new DesignerDataCatalog(7,
    [Entry("value", "int"), Entry("record", "object"), Entry("items", "array"), Entry("run", "none", true)]);
var registry = new DesignerDragRegistry();
registry.SetCatalog("target", catalog);
Check(!registry.BeginBinding("run", "", "none", "target", 7), "Actions cannot become bindings");
Check(!registry.BeginBinding("value", "", "int", "other", 7), "Source from other connection rejected");
Check(!registry.BeginBinding("value", "", "int", "target", 6), "Old catalog selection rejected");
Check(registry.BeginBinding("value", "", "int", "target", 7), "Known binding selected");
Check(registry.CanDrop(DesignerDropTarget.PresentationArgument, "target", "double"), "Numeric family compatible");
Check(!registry.CanDrop(DesignerDropTarget.PresentationArgument, "target", "boolean"), "Boolean rejects number");
Check(registry.GetDropStatus(DesignerDropTarget.Prompt, "other") == DesignerDropStatus.WrongConnection,
    "Drop cannot cross connections");
Check(registry.GetDropStatus((DesignerDropTarget)99, "target") == DesignerDropStatus.UnsupportedTarget,
    "Unregistered target rejected");
Check(registry.BeginBinding("record", "/a~1b/~0x", "string", "target", 7), "Escaped pointer accepted");
var escaped = registry.CreateDrop(DesignerDropTarget.PresentationArgument, "target")!;
Check(escaped.BindingExpression["path"]![0]!.GetValue<string>() == "a/b" &&
    escaped.BindingExpression["path"]![1]!.GetValue<string>() == "~x", "Pointer segments unescaped once");
Check(!registry.BeginBinding("record", "/invalid~3", "string", "target", 7), "Invalid escape rejected");
Check(registry.Pending is null, "Invalid new source clears previous selection");
Check(registry.BeginBinding("items", "/0", "number", "target", 7), "Array item selected");
Check(registry.CreateDrop(DesignerDropTarget.Prompt, "target")!.BindingExpression["path"]![0]!.GetValue<int>() == 0,
    "Array index encoded as number");
Check(registry.BeginBinding("record", "/0", "number", "target", 7), "Numeric object key selected");
Check(registry.CreateDrop(DesignerDropTarget.Prompt, "target")!.BindingExpression["path"]![0]!.GetValue<string>() == "0",
    "Numeric object key encoded as string");
registry.SetFields("record", [new("/children", "array", "", "")], "target", 7);
Check(registry.BeginBinding("record", "/children/2", "number", "target", 7), "Nested array selected");
Check(registry.CreateDrop(DesignerDropTarget.Prompt, "target")!.BindingExpression["path"]![1]!.GetValue<int>() == 2,
    "Nested array uses field metadata");
registry.BeginBinding("value", "", "int", "target", 7);
registry.SetCatalog("target", catalog with { Revision = 8 });
Check(registry.GetDropStatus(DesignerDropTarget.Prompt, "target") == DesignerDropStatus.StaleCatalog,
    "Catalog change invalidates old selection");
registry.SetCatalog("target", new(9, [Entry("record", "object")]));
Check(registry.GetDropStatus(DesignerDropTarget.Prompt, "target") == DesignerDropStatus.RemovedSource,
    "Removed source rejected");
registry.SetCatalog("target", catalog);
registry.BeginBinding("value", "", "int", "target", 7);
try
{
    await registry.DropAsync(DesignerDropTarget.Prompt, "target", _ => throw new InvalidOperationException("callback"));
    throw new Exception("Expected callback failure");
}
catch (InvalidOperationException error) when (error.Message == "callback") { }
Check(registry.Pending is not null, "Callback failure keeps selection");
var calls = 0;
var dropped = await registry.DropAsync(DesignerDropTarget.Prompt, "target", command =>
{
    calls++;
    Check(command.Kind == DesignerDropCommandKind.InsertPromptReference &&
        command.PromptText == "{\"source\":\"value\"}", "Prompt command carries reference only");
    return Task.CompletedTask;
});
Check(dropped && calls == 1 && registry.Pending is null, "One successful dispatch consumes selection");
Check(!await registry.DropAsync(DesignerDropTarget.Prompt, "target", _ => { calls++; return Task.CompletedTask; }) && calls == 1,
    "Repeated apply cannot duplicate consumed drop");
Console.WriteLine($"Designer interaction checks passed: {checks}");
