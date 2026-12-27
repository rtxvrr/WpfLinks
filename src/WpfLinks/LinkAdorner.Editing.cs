// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

internal sealed partial class LinkAdorner
{
    private LinkDraft? activeDraft;
    private LinkDraft? previewDraft;
    private Point pointer;
    private LinkHints? hints;
    private bool toolsDirty;
    private bool highlighting;
    private DrawingVisual? handles;
    private Brush? handleInk, handlePaper;
    private Point? sourceHandle;
    private Point? targetHandle;

    internal void SetDraft(LinkDraft? value, Point? at = null)
    {
        keyboardTarget = null;
        activeDraft = value;
        bridgesDirty = true;
        previewDraft = at.HasValue ? value : null;
        pointer = at.GetValueOrDefault();
        InvalidateTools();
    }

    internal void InvalidateTools()
    {
        hints = null;
        toolsDirty = true;
        Schedule();
    }

    internal void MovePreview(Point point)
    {
        pointer = point;
        Schedule();
    }

    internal UIElement? VisibleEndpoint(EndpointKey key)
    {
        EnsureFresh();
        var owner = endpoints.GetValueOrDefault(key.Id);
        if (owner == null || Links.GetId(owner) != key.Id || !owner.IsVisible || !owner.IsEnabled ||
            !owner.IsHitTestVisible || !host.IsAncestorOf(owner) || Resolve(key.Id) == null ||
            !PortExists(key.Id, key.Port) || Links.GetEndpointExists(host)?.Invoke(key.Id, key.Port) == false)
            return null;
        return owner;
    }

    // A real, ambiguous ID must never fall back to a virtual row. A collapsed
    // child can still be valid even though the only rendered port is its parent's.
    private bool Known(EndpointKey key)
    {
        var exists = Links.GetEndpointExists(host)?.Invoke(key.Id, key.Port);
        if (exists == false || endpoints.TryGetValue(key.Id, out var raw) && raw == null)
            return false;
        var mapped = projection.Project(key);
        if (!endpoints.TryGetValue(mapped.Id, out var element))
            return exists == true || Links.GetVirtualLayout(host)?.Locate(mapped.Id, mapped.Port) != null;
        if (element == null || !element.IsEnabled || !element.IsHitTestVisible ||
            !element.IsVisible || !host.IsAncestorOf(element) || Links.GetId(element) != mapped.Id)
            return false;
        return mapped.Port == null || Links.GetPorts(element)?.Count(p => p.Id == mapped.Port) == 1;
    }

    internal bool StillValid(LinkDraft draft)
    {
        EnsureFresh();
        if (!host.IsVisible || !host.IsEnabled || !host.IsHitTestVisible)
            return false;
        if (draft.Original is not { } link)
            return Known(draft.Fixed);
        return projection.OwnerOf(link) >= 0 && ReferenceEquals(Links.GetSelectedLink(host), link) &&
            Known(new(link.Source, link.SourcePort)) && Known(new(link.Target, link.TargetPort));
    }

    private void RefreshTools()
    {
        toolsDirty = false;
        if (activeDraft != null && !StillValid(activeDraft))
            Links.Session(host)?.Cancel();
        var show = activeDraft != null && Links.GetHighlightTargets(host);
        if (show)
            hints ??= new LinkHints(host, activeDraft!.Original);
        if (show || highlighting)
            ports.Highlight(show ? hints : null, activeDraft);
        highlighting = show;
        RefreshHandles();
    }

    internal void Hover(PortHit? hit)
    {
        var result = hit is { } port && hints != null && Links.GetId(port.Owner) is { } id
            ? ports.Hint(new(id, port.PortId)) : null;
        Links.Hint(host, result);
    }

    private void DrawPreview()
    {
        LinkRoute? route = null;
        if (keyboardTarget is { } selected && activeDraft is { } keyboard)
            route = KeyboardRoute(keyboard, selected);
        else if (previewDraft is { } draft)
        {
            var key = projection.Project(draft.Fixed);
            var anchor = Resolve(key.Id);
            var from = key.Port != null ? ports.Find(key) :
                anchor is { } bounds ? Attachment.Automatic(bounds, pointer) : null;
            from ??= Boundary(key);
            var target = Links.Session(host)?.PickPreview(pointer);
            if (hints != null)
                Hover(target);
            if (from is { } start && (key.Port != null || anchor?.Contains(pointer) != true))
            {
                var snap = target is { PortId: not null } hit && Links.GetId(hit.Owner) is { } id && id != key.Id
                    ? ports.Find(new(id, hit.PortId)) : null;
                var end = snap ?? new Attachment(pointer, -start.Outward);
                route = LinkRoute.Create(draft.MovingSource ? end : start, draft.MovingSource ? start : end,
                    draft.Original?.Shape ?? Links.GetShape(host), Links.GetCurvature(host), surface: host.RenderSize);
            }
        }
        var width = activeDraft?.Original?.Thickness is double t && t > 0 && Compatibility.IsFinite(t)
            ? t : Links.GetThickness(host);
        guide.Draw(route, ink ?? Links.GetStroke(host), width,
            ink == null ? activeDraft?.Original?.Color : null, paper: paper, active: true);
    }

    internal Point? GetHandle(bool source)
    {
        EnsureFresh();
        return source ? sourceHandle : targetHandle;
    }

    private void RefreshHandles()
    {
        Point? a = null, b = null;
        if (activeDraft == null && Links.GetAllowReconnect(host) && Links.GetSelectedLink(host) is { } selected &&
            lines.TryGetValue(highlighted, out var line) && line.Route is { } route &&
            projection[highlighted] is { } edge)
        {
            bool reversed = projection.Project(new(selected.Source, selected.SourcePort)) == edge.End;
            a = Inset(line.Stem?.Route ?? route, !reversed, line.HandleInset(!reversed));
            b = Inset(route, reversed, line.HandleInset(reversed));
        }

        if (a == sourceHandle && b == targetHandle && ink == handleInk && paper == handlePaper)
            return;
        handleInk = ink;
        handlePaper = paper;
        sourceHandle = a;
        targetHandle = b;
        if (handles == null)
        {
            handles = new DrawingVisual();
            ports.Visual.Children.Add(handles);
        }
        using var drawing = handles.RenderOpen();
        if (a.HasValue && b.HasValue)
        {
            var border = new Pen(ink ?? Brushes.DarkOrange, 2.5);
            drawing.DrawEllipse(paper ?? Brushes.White, border, a.Value, 6, 6);
            drawing.DrawEllipse(ink ?? Brushes.DarkOrange, null, a.Value, 3, 3);
            drawing.DrawEllipse(paper ?? Brushes.White, border, b.Value, 6, 6);
        }
    }

    // Parameter speed varies across route shapes. Keep handles near their
    // ports without covering the normal drag target.
    private Point Inset(LinkRoute route, bool start, double inset)
    {
        var origin = start ? route.Start : route.End;
        double low = 0, high = .28;
        for (int i = 0; i < 9; i++)
        {
            double t = (high + low) / 2;
            if ((route.At(start ? t : 1 - t) - origin).LengthSquared < inset * inset)
                low = t;
            else
                high = t;
        }
        // A cell's port can be next to a scroll bar or row header. A handle
        // on that control would be visible but could not receive the gesture.
        var session = Links.Session(host);
        var point = route.At(start ? high : 1 - high);
        if (session == null)
            return point;
        double step = Compatibility.Clamp(8 / Math.Max(1, (route.End - route.Start).Length), .01, .05);
        for (double t = high; t < .44; t += step)
        {
            var candidate = route.At(start ? t : 1 - t);
            if (session.CanStartHandle(candidate) &&
                session.CanStartHandle(candidate + new Vector(5, 0)) &&
                session.CanStartHandle(candidate - new Vector(5, 0)))
                return candidate;
        }
        return point;
    }
}
