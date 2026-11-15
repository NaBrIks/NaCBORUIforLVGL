// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using System.Text.Json.Nodes;
namespace NaCBORUI.Designer.App.Components.Editor;
public sealed record EditorEditRequest(string Path, string Title, string Kind, JsonNode? Value);
