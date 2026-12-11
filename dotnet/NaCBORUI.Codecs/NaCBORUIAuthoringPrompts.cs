// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
namespace NaCBORUI.Codecs;

/// <summary>Provides the versioned English authoring prompts and references bundled with NaCBORUI.Codecs.</summary>
public static class NaCBORUIAuthoringPrompts
{
    public static string ReadResource(string logicalName)
    {
        var assembly = typeof(NaCBORUIAuthoringPrompts).Assembly;
        using var stream = assembly.GetManifestResourceStream(logicalName)
            ?? throw new InvalidOperationException($"Missing embedded NaCBORUI resource: {logicalName}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static string SystemPrompt => ReadResource("NaCBORUI.Codecs.Prompts.System.md");
    public static string LayoutReference => ReadResource("NaCBORUI.Codecs.Prompts.Layout.md");
    public static string StylesReference => ReadResource("NaCBORUI.Codecs.Prompts.Styles.md");
    public static string StyleContractJson => ReadResource("NaCBORUI.Codecs.Contracts.style-api-v2.json");
    public static string ScreenContractJson => ReadResource("NaCBORUI.Codecs.Contracts.screen-api-v3.json");

    public static string ReadCombinedEnglishPrompts() =>
        string.Join("\n\n", SystemPrompt, LayoutReference, StylesReference);
}
