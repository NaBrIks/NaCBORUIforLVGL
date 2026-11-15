// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
using Microsoft.AspNetCore.Components;

namespace NaCBORUI.Designer.App.Components.Studio;

public enum StudioDockEdge { Left, Right, Top, Bottom, Floating }

public sealed record StudioDockPanel(string Id, string Title, StudioDockEdge DefaultEdge, RenderFragment Content);
