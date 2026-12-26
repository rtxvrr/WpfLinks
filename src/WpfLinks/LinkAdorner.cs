// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfLinks;

internal sealed class LinkAdorner : Adorner, IDisposable
{
    private static readonly Pen Stroke = MakePen(Color.FromRgb(37, 110, 201));
    private static readonly Pen Guide = MakePen(Color.FromRgb(0, 144, 126));
    private readonly ObservableCollection<Link> links;
    private readonly VisualCollection children;
    private readonly List<Line> lines = [];
    private readonly Dictionary<string, UIElement?> endpoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Anchor?> bounds = new(StringComparer.Ordinal);
    private readonly HashSet<Transform> observed = [];
    private UIElement? origin;
    private Point pointer;
    private bool pending;
    private bool indexDirty = true;
    private bool positionsDirty = true;

    internal LinkAdorner(FrameworkElement host, ObservableCollection<Link> links) : base(host)
    {
        this.links = links;
        children = new VisualCollection(this);
        IsHitTestVisible = false;
        Focusable = false;
    }

    protected override int VisualChildrenCount => children.Count;
    protected override Visual GetVisualChild(int index) => children[index];

    private static Pen MakePen(Color color)
    {
        var pen = new Pen(new SolidColorBrush(color), 2)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        pen.Freeze();
        return pen;
    }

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
            StopObserving();
            if (links.Count > 0)
                Index(AdornedElement);
            indexDirty = false;
        }
        if (positionsDirty || lines.Count != links.Count + 1)
        {
            RefreshLines();
            positionsDirty = false;
        }

        Segment? preview = null;
        if (origin != null && AdornedElement.IsAncestorOf(origin) && MeasureAnchor(origin) is { } start
            && !start.Contains(pointer))
            preview = new Segment(start.EdgeToward(pointer), pointer);
        lines[^1].Draw(preview, Guide);

        if (origin == null && links.Count == 0)
            StopObserving();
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

        for (int i = 0; i < links.Count; i++)
        {
            var link = links[i];
            Segment? segment = null;
            if (Resolve(link.Source) is { } a && Resolve(link.Target) is { } b
                && a.Center != b.Center && !a.Contains(b.Center) && !b.Contains(a.Center))
                segment = new Segment(a.EdgeToward(b.Center), b.EdgeToward(a.Center));

            lines[i].Draw(segment, Stroke);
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
            if (transform is { IsFrozen: false } && observed.Add(transform))
                transform.Changed += TransformChanged;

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

    private readonly record struct Segment(Point Start, Point End);

    private sealed class Line
    {
        internal DrawingVisual Visual { get; } = new();
        private Segment? previous;
        private Pen? previousPen;

        internal void Draw(Segment? value, Pen pen)
        {
            if (value == previous && (value == null || pen == previousPen))
                return;

            previous = value;
            previousPen = pen;
            using var drawing = Visual.RenderOpen();
            if (value is { } segment)
                drawing.DrawLine(pen, segment.Start, segment.End);
        }
    }
}
