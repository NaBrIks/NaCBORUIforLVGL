// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using NaCBORUI.Designer.Core.Editing;

namespace NaCBORUI.Designer.App.Services;

public sealed partial class DesignerSessionAdapter
{
    public DesignerPropertyCatalog EditorProperties => IsConnected && _session is { } session
        ? session.EditorProperties : DesignerPropertyCatalog.Empty;

    public Task<DesignerProjectDocument> ReadEditorProjectAsync(CancellationToken token = default)
    {
        var session = GetEditorSession();
        return Task.Run(() => session.ReadEditorProjectAsync(token), token);
    }

    public Task<string> ValidateEditorProjectAsync(DesignerProjectDocument document, CancellationToken token = default)
    {
        var session = GetEditorSession();
        return Task.Run(async () => { await session.ValidateEditorProjectAsync(document, token); return _text["Проверка пройдена"]; }, token);
    }

    public Task<string> PreviewEditorProjectAsync(DesignerProjectDocument document, string screen, CancellationToken token = default)
    {
        var session = GetEditorSession();
        return Task.Run(async () => { await session.PreviewEditorProjectAsync(document, screen, token); return _text["Предпросмотр обновлён"]; }, token);
    }

    public Task<string> SaveEditorProjectAsync(DesignerProjectDocument document, CancellationToken token = default)
    {
        var session = GetEditorSession();
        return Task.Run(async () => { await session.SaveEditorProjectAsync(document, token); return _text["Сохранено"]; }, token);
    }

    private NaCBORUI.Designer.Core.DesignerSession GetEditorSession() =>
        IsConnected && _session is { } session ? session :
        throw new InvalidOperationException("Нет подключения к устройству");
}
