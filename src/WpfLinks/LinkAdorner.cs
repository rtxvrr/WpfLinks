// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfLinks;

internal sealed class LinkAdorner : Adorner, IDisposable
{
    private readonly FrameworkElement host;
    private readonly ObservableCollection<Link> links;
    private readonly VisualCollection children;
    private readonly List<Line> lines = [];
    private readonly Dictionary<string, UIElement?> endpoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Anchor?> bounds = new(StringComparer.Ordinal);
    private HashSet<Transform> observed = [];
    private HashSet<Transform> current = [];
    private UIElement? origin;
    private Point pointer;
    private bool pending;
    private bool indexDirty = true;
    private bool positionsDirty = true;
    private bool scanOnLayout;

    internal LinkAdorner(FrameworkElement host, ObservableCollection<Link> links) : base(host)
    {
        this.host = host;
        this.links = links;
        children = new VisualCollection(this);
        IsHitTestVisible = false;
        Focusable = false;
    }

    protected override int VisualChildrenCount => children.Count;
    protected override Visual GetVisualChild(int index) => children[index];

    internal void Preview(UIElement? element, Point point)
    {
        origin = element;
        pointer = point;
        Schedule();
    }

    internal void RequestRefresh(bool reindex = false)
    {
        indexDirty |= reindex;
        positionsDirty = true;
        Schedule();
    }

    internal void LayoutChanged()
    {
        // LayoutUpdated is dispatcher-wide. Most layouts only need fresh coordinates.
        if (!indexDirty && !scanOnLayout)
        {
            foreach (var endpoint in endpoints.Values)
            {
                if (endpoint == null || !AdornedElement.IsAncestorOf(endpoint))
                {
                    indexDirty = true;
                    break;
                }
            }
        }
        RequestRefresh(reindex: scanOnLayout);
    }

    private void Schedule()
    {
        if (pending)
            return;

        pending = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e) => Refresh();

    internal void Refresh()
    {
        if (pending)
        {
            CompositionTarget.Rendering -= OnFrame;
            pending = false;
        }

        if (indexDirty)
        {
            endpoints.Clear();
            scanOnLayout = false;
            if (links.Count > 0)
                Index(AdornedElement);
            indexDirty = false;
        }
        var refreshAll = positionsDirty || lines.Count != links.Count + 1;
        if (refreshAll)
        {
            current.Clear();
            RefreshLines();
            positionsDirty = false;
        }

        LinkRoute? preview = null;
        if (origin != null && AdornedElement.IsAncestorOf(origin) && MeasureAnchor(origin) is { } start
            && !start.Contains(pointer))
        {
            var from = Attachment.Automatic(start, pointer);
            preview = LinkRoute.Create(from, new Attachment(pointer, -from.Outward),
                Links.GetShape(host), Links.GetCurvature(host));
        }
        lines[^1].Draw(preview, Links.GetStroke(host), Links.GetThickness(host), null);

        if (refreshAll)
        {
            foreach (var transform in observed)
                if (!current.Contains(transform) && !transform.IsFrozen)
                    transform.Changed -= TransformChanged;
            (observed, current) = (current, observed);
            current.Clear();
        }
    }

    private void RefreshLines()
    {
        bounds.Clear();
        while (lines.Count > links.Count + 1)
        {
            children.RemoveAt(lines.Count - 1);
            lines.RemoveAt(lines.Count - 1);
        }
        while (lines.Count < links.Count + 1)
        {
            var line = new Line();
            lines.Add(line);
            children.Add(line.Visual);
        }

        var shape = Links.GetShape(host);
        var curvature = Links.GetCurvature(host);
        var stroke = Links.GetStroke(host);
        var thickness = Links.GetThickness(host);
        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            LinkRoute? route = null;
            if (Resolve(link.Source) is { } a && Resolve(link.Target) is { } b)
            {
                var start = Attachment.Automatic(a, b.Center);
                var end = Attachment.Automatic(b, a.Center);
                // Overlapping endpoints can leave no visible gap along the center line.
                if (Vector.Multiply(end.Position - start.Position, b.Center - a.Center) > 0)
                    route = LinkRoute.Create(start, end, link.Shape ?? shape, curvature);
            }

            var width = link.Thickness is double t && t > 0 && double.IsFinite(t) ? t : thickness;
            lines[i].Draw(route, stroke, width, link.Color);
        }
    }

    private void Index(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); ++i)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is not Visual || child is AdornerLayer ||
                child is FrameworkElement nested && Links.GetConnections(nested) != null)
                continue;

            if (child is UIElement element && Links.GetId(element) is { Length: > 0 } id)
            {
                // A plain UIElement has no Loaded event.
                scanOnLayout |= element is not FrameworkElement;
                // A duplicate ID has no unambiguous endpoint.
                if (!endpoints.TryAdd(id, element))
                    endpoints[id] = null;
            }

            Index(child);
        }
    }

    internal bool IsUniquePair(UIElement source, string from, UIElement target, string to)
    {
        endpoints.Clear();
        Index(AdornedElement);
        return endpoints.GetValueOrDefault(from) == source && endpoints.GetValueOrDefault(to) == target;
    }

    private Anchor? Resolve(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;
        if (bounds.TryGetValue(id, out var value))
            return value;
        var element = endpoints.GetValueOrDefault(id);
        scanOnLayout |= element == null;
        return bounds[id] = element != null ? MeasureAnchor(element) : null;
    }

    private Anchor? MeasureAnchor(UIElement element)
    {
        if (!element.IsVisible || element.RenderSize.IsEmpty || !AdornedElement.IsAncestorOf(element))
            return null;

        var size = element.RenderSize;
        var toHost = element.TransformToAncestor(AdornedElement);
        var zero = toHost.Transform(new Point());
        var anchor = new Anchor(zero, toHost.Transform(new Point(size.Width, 0)) - zero,
            toHost.Transform(new Point(0, size.Height)) - zero);

        var center = new Point(size.Width / 2, size.Height / 2);
        for (Visual? visual = element; visual != null && visual != AdornedElement;
            visual = VisualTreeHelper.GetParent(visual) as Visual)
        {
            // Animated RenderTransforms can move a control without a layout pass.
            var transform = VisualTreeHelper.GetTransform(visual);
            if (transform is { IsFrozen: false })
            {
                current.Add(transform);
                if (observed.Add(transform))
                    transform.Changed += TransformChanged;
            }

            if (visual is ScrollContentPresenter viewport &&
                !new Rect(viewport.RenderSize).Contains(element.TranslatePoint(center, viewport)))
                return null;
        }

        return anchor.IsValid && new Rect(AdornedElement.RenderSize).Contains(anchor.Center) ? anchor : null;
    }

    private void TransformChanged(object? sender, EventArgs e) => RequestRefresh();

    private void StopObserving()
    {
        foreach (var transform in observed)
            if (!transform.IsFrozen)
                transform.Changed -= TransformChanged;
        observed.Clear();
    }

    public void Dispose()
    {
        if (pending)
            CompositionTarget.Rendering -= OnFrame;
        StopObserving();
    }

    private sealed class Line
    {
        internal DrawingVisual Visual { get; } = new();
        private LinkRoute? previous;
        private Brush? stroke;
        private Color? color;
        private Pen? pen;
        private StreamGeometry? path;

        internal void Draw(LinkRoute? value, Brush brush, double thickness, Color? tint)
        {
            bool restyle = pen == null || stroke != brush || color != tint || pen.Thickness != thickness;
            if (value == previous && (value == null || !restyle))
                return;

            if (value != previous)
                path = value?.Geometry();
            previous = value;
            using var drawing = Visual.RenderOpen();
            if (path == null)
                return;
            if (restyle)
            {
                stroke = brush;
                color = tint;
                pen = new Pen(tint.HasValue ? new SolidColorBrush(tint.Value) : brush, thickness)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round
                };
                if (tint.HasValue || brush.IsFrozen)
                    pen.Freeze();
            }
            drawing.DrawGeometry(null, pen, path);
        }
    }
}
