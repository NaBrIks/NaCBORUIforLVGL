// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov

namespace NaCBORUI.Designer.App.Components.Chat;

public sealed class DraftFile(string name, string mimeType, string? dataUrl, string? textContent) : IDisposable
{
    public string Name { get; } = name;
    public string MimeType { get; } = mimeType;
    public string? DataUrl { get; } = dataUrl;
    public string? TextContent { get; } = textContent;
    public string? PreviewDataUrl => DataUrl;
    public void Dispose() { }
}
