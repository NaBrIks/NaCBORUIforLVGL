// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using Microsoft.AspNetCore.Components;
using NaCBORUI.Designer.App.Services;

namespace NaCBORUI.Designer.App.Components.Settings;

public partial class SettingsPanel
{
    [Inject] private UiText T { get; set; } = default!;
    [Parameter, EditorRequired] public DesignerSettings Settings { get; set; } = new();
    [Parameter] public EventCallback<DesignerSettings> OnSaveModel { get; set; }
    [Parameter] public EventCallback<DesignerSettings> OnSaveConnections { get; set; }
    [Parameter] public EventCallback OnTabChanged { get; set; }
    [Parameter] public EventCallback<string> OnLanguageChanged { get; set; }
    [Parameter] public string? SavedNotice { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }
    [Parameter] public EventCallback<DesignerSettings> OnLoadModels { get; set; }
    [Parameter] public IReadOnlyList<string> Models { get; set; } = Array.Empty<string>();
    [Parameter] public bool LoadingModels { get; set; }
    [Parameter] public string? Error { get; set; }
    private enum SettingsTab { Devices, Model, Language }
    private SettingsTab Tab;
    private bool DevicesTab => Tab == SettingsTab.Devices;
    private bool ModelTab => Tab == SettingsTab.Model;
    private bool LanguageTab => Tab == SettingsTab.Language;
    private string PanelId => ModelTab ? "model-settings" : LanguageTab ? "language-settings" : "target-settings";
    private DesignerSettings ModelDraft = new();
    private DesignerSettings ConnectionDraft = new();
    private DesignerSettings? _source;

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(_source, Settings)) return;
        if (_source is null) { ModelDraft = Settings.Clone(); ConnectionDraft = Settings.Clone(); }
        else if (ModelTab) ModelDraft = Settings.Clone();
        else if (DevicesTab) ConnectionDraft = Settings.Clone();
        _source = Settings;
    }

    private async Task SelectTab(SettingsTab tab)
    {
        if (Tab == tab) return;
        Tab = tab;
        await OnTabChanged.InvokeAsync();
    }
    private Task Save()
    {
        if (ModelTab) return OnSaveModel.InvokeAsync(ModelDraft);
        ConnectionDraft.CaptureSelectedConnection();
        return OnSaveConnections.InvokeAsync(ConnectionDraft);
    }
    private Task ChangeLanguage(ChangeEventArgs args) =>
        OnLanguageChanged.InvokeAsync(args.Value?.ToString() ?? string.Empty);
}
