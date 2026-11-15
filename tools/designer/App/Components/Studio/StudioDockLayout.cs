// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
namespace NaCBORUI.Designer.App.Components.Studio;

internal enum DockPlacement { Tabs, Left, Right, Top, Bottom, Float }

internal sealed record DockNode(string Id, string[]? Tabs = null, string? Active = null,
    DockNode? First = null, DockNode? Second = null, bool Columns = false, double Ratio = .5)
{
    public static DockNode Group(params string[] tabs) => new(Guid.NewGuid().ToString("N"), tabs, tabs[0]);
    public static DockNode Split(DockNode first, DockNode second, bool columns, double ratio) =>
        new(Guid.NewGuid().ToString("N"), First: first, Second: second, Columns: columns, Ratio: ratio);

    public bool IsSplit => First is not null && Second is not null;
    public DockNode? Find(string id) => Id == id ? this : First?.Find(id) ?? Second?.Find(id);

    public DockNode? Edit(string id, Func<DockNode, DockNode?> change)
    {
        if (Id == id) return change(this);
        if (!IsSplit) return this;
        var first = First!.Edit(id, change);
        var second = Second!.Edit(id, change);
        if (first is null) return second;
        if (second is null) return first;
        return this with { First = first, Second = second };
    }

    public IEnumerable<string> PanelIds() => IsSplit
        ? First!.PanelIds().Concat(Second!.PanelIds()) : Tabs ?? [];
}

internal sealed record FloatingDock(DockNode Root, int X, int Y, int Width = 380, int Height = 300);

internal sealed record AutoHiddenDock(DockNode Group, DockPlacement Edge, string Anchor, DockPlacement Side, double Size);

internal sealed record StudioDockLayout(DockNode Root, FloatingDock[] Floating, AutoHiddenDock[]? AutoHidden = null)
{
    public const string PreviewId = "preview";
    public const string FrameId = "frame";

    public static StudioDockLayout Default(IReadOnlyList<StudioDockPanel> panels)
    {
        var root = new DockNode(PreviewId);
        foreach (var edge in new[] { StudioDockEdge.Right, StudioDockEdge.Left, StudioDockEdge.Top, StudioDockEdge.Bottom })
        {
            var tabs = panels.Where(panel => panel.DefaultEdge == edge).Select(panel => panel.Id).ToArray();
            if (tabs.Length > 0)
                root = Beside(root, DockNode.Group(tabs), Enum.Parse<DockPlacement>(edge.ToString()), edge switch
                {
                    StudioDockEdge.Left => .18,
                    StudioDockEdge.Right => .28,
                    _ => .27
                });
        }
        return new(root, panels.Where(p => p.DefaultEdge == StudioDockEdge.Floating)
            .Select((p, i) => new FloatingDock(DockNode.Group(p.Id), 100 + i * 30, 80 + i * 28)).ToArray());
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<AutoHiddenDock> Hidden => AutoHidden ?? [];
    public DockNode? Find(string id) => Root.Find(id) ?? Hidden.FirstOrDefault(item => item.Group.Id == id)?.Group ??
        Floating.Select(window => window.Root.Find(id)).FirstOrDefault(node => node is not null);
    public FloatingDock? WindowFor(string id) => Floating.FirstOrDefault(window => window.Root.Find(id) is not null);

    public StudioDockLayout Edit(string id, Func<DockNode, DockNode?> change)
    {
        if (Root.Find(id) is not null) return this with { Root = Root.Edit(id, change) ?? new(PreviewId) };
        if (Hidden.FirstOrDefault(item => item.Group.Id == id) is { } hidden)
        {
            var updated = change(hidden.Group);
            return this with { AutoHidden = updated is null
                ? Hidden.Where(item => item != hidden).ToArray()
                : Hidden.Select(item => item == hidden ? item with { Group = updated } : item).ToArray() };
        }
        var windows = new List<FloatingDock>(Floating.Length);
        foreach (var window in Floating)
        {
            var edited = window.Root.Edit(id, change);
            if (edited is not null) windows.Add(window with { Root = edited });
        }
        return this with { Floating = windows.ToArray() };
    }

    public StudioDockLayout Unpin(string id, DockPlacement edge)
    {
        var group = Root.Find(id);
        if (group?.Tabs is null || Parent(Root, id) is not { } parent) return this;
        var first = parent.First!.Id == id;
        var anchor = first ? parent.Second! : parent.First!;
        var side = parent.Columns
            ? first ? DockPlacement.Left : DockPlacement.Right
            : first ? DockPlacement.Top : DockPlacement.Bottom;
        var hidden = new AutoHiddenDock(group, edge, anchor.Id, side, first ? parent.Ratio : 1 - parent.Ratio);
        var detached = Edit(id, _ => null);
        return detached with { AutoHidden = [.. Hidden, hidden] };
    }

    public StudioDockLayout Pin(string id)
    {
        if (Hidden.FirstOrDefault(item => item.Group.Id == id) is not { } hidden) return this;
        var layout = Edit(id, _ => null);
        if (layout.Root.Find(hidden.Anchor) is not null)
            return layout.Edit(hidden.Anchor, node => Beside(node, hidden.Group, hidden.Side, hidden.Size));
        return layout with { Root = Beside(layout.Root, hidden.Group, hidden.Edge, .28) };
    }

    private static DockNode? Parent(DockNode node, string id)
    {
        if (!node.IsSplit) return null;
        if (node.First!.Id == id || node.Second!.Id == id) return node;
        return Parent(node.First, id) ?? Parent(node.Second, id);
    }

    public StudioDockLayout Drop(string sourceId, string? panelId, string targetId, DockPlacement placement,
        int index, int x, int y, int width, int height)
    {
        var source = Find(sourceId);
        if (source is null || source.Id == PreviewId || source.PanelIds().Contains(PreviewId)) return this;
        if (panelId is not null && !(source.Tabs?.Contains(panelId) ?? false)) return this;
        var dragged = panelId is null ? source : DockNode.Group(panelId);
        var existingWindow = WindowFor(sourceId);

        if (Hidden.Any(item => item.Group.Id == targetId)) return this;
        if (placement == DockPlacement.Tabs && sourceId == targetId && panelId is not null && source.Tabs!.Length > 1)
        {
            return Edit(sourceId, node =>
            {
                var tabs = node.Tabs!.Where(id => id != panelId).ToList();
                tabs.Insert(Math.Clamp(index, 0, tabs.Count), panelId);
                return node with { Tabs = tabs.ToArray(), Active = panelId };
            });
        }

        var splittingOwnTabs = panelId is not null && sourceId == targetId && source.Tabs!.Length > 1 &&
                               placement is not (DockPlacement.Tabs or DockPlacement.Float);
        if (placement != DockPlacement.Float && !splittingOwnTabs && source.Find(targetId) is not null) return this;
        if (placement == DockPlacement.Float && existingWindow?.Root.Id == sourceId &&
            (panelId is null || source.Tabs?.Length == 1))
        {
            var moved = existingWindow with { X = x, Y = y };
            return this with { Floating = Floating.Where(window => window != existingWindow).Append(moved).ToArray() };
        }

        var result = Edit(sourceId, node =>
        {
            if (panelId is null) return null;
            var remaining = node.Tabs!.Where(id => id != panelId).ToArray();
            if (remaining.Length == 0) return null;
            return node with { Tabs = remaining, Active = node.Active == panelId ? remaining[0] : node.Active };
        });
        if (placement == DockPlacement.Float)
            return result with { Floating = [.. result.Floating, new(dragged, x, y, width, height)] };
        if (targetId == FrameId)
            return placement == DockPlacement.Tabs ? this : result with { Root = Beside(result.Root, dragged, placement, .28) };
        var target = result.Find(targetId);
        if (target is null) return this;
        if (placement != DockPlacement.Tabs)
            return result.Edit(targetId, node => Beside(node, dragged, placement, .5));
        if (target.Tabs is null) return this;
        var merged = target.Tabs.ToList();
        var incoming = dragged.PanelIds().ToArray();
        merged.InsertRange(Math.Clamp(index < 0 ? merged.Count : index, 0, merged.Count), incoming);
        var active = dragged.Active ?? incoming[0];
        return result.Edit(targetId, node => node with { Tabs = merged.ToArray(), Active = active });
    }

    private static DockNode Beside(DockNode target, DockNode incoming, DockPlacement side, double size)
    {
        var leading = side is DockPlacement.Left or DockPlacement.Top;
        var columns = side is DockPlacement.Left or DockPlacement.Right;
        return leading ? DockNode.Split(incoming, target, columns, size) : DockNode.Split(target, incoming, columns, 1 - size);
    }

    public bool IsValid(IReadOnlyList<StudioDockPanel> panels)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var allowed = panels.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return Root is not null && Floating is not null && Visit(Root, 0, true) &&
               Floating.All(window => window is not null && Visit(window.Root, 0, false)) &&
               Hidden.All(item => item is not null && item.Group?.Tabs is not null && item.Edge is >= DockPlacement.Left and <= DockPlacement.Bottom &&
                   item.Side is >= DockPlacement.Left and <= DockPlacement.Bottom && item.Size is >= .1 and <= .9 && Visit(item.Group, 0, false)) &&
               ids.Contains(PreviewId) && seen.SetEquals(allowed);

        bool Visit(DockNode? node, int depth, bool previewAllowed)
        {
            if (node is null || depth > panels.Count + 1 || string.IsNullOrEmpty(node.Id) || !ids.Add(node.Id)) return false;
            if (node.Id == PreviewId) return previewAllowed && node.First is null && node.Second is null && node.Tabs is null;
            if (node.IsSplit)
                return double.IsFinite(node.Ratio) && node.Ratio is >= .1 and <= .9 &&
                       Visit(node.First, depth + 1, previewAllowed) && Visit(node.Second, depth + 1, previewAllowed);
            return node.First is null && node.Second is null && node.Tabs is { Length: > 0 } tabs &&
                   tabs.Contains(node.Active) && tabs.All(id => allowed.Contains(id) && seen.Add(id));
        }
    }
}
