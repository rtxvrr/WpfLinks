// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

internal readonly record struct PortHit(UIElement Owner, string? PortId);

internal sealed class PortScene
{
    private static readonly Pen Outline = CreateOutline();
    private readonly Dictionary<EndpointKey, int> index = [];
    private readonly List<Mark> markers = [];
    private readonly HashSet<string> ids = new(StringComparer.Ordinal);
    private int count;
    private int visibleCount;
    private bool changed;

    private readonly record struct Mark(EndpointKey Key, UIElement Owner, Attachment Anchor,
        Brush Fill, double Radius);

    internal DrawingVisual Visual { get; } = new();

    private static Pen CreateOutline()
    {
        var pen = new Pen(Brushes.White, 1.6);
        pen.Freeze();
        return pen;
    }

    internal void Begin()
    {
        count = 0;
        changed = false;
        index.Clear();
    }

    internal void Add(UIElement owner, string id, Anchor bounds, PortCollection ports, Brush stroke,
        Rect viewport)
    {
        ids.Clear();
        for (int i = 0; i < ports.Count; i++)
        {
            var port = ports[i];
            if (string.IsNullOrWhiteSpace(port.Id))
                continue;
            var key = new EndpointKey(id, port.Id);
            if (!ids.Add(port.Id))
            {
                changed |= index.Remove(key);
                continue;
            }
            var anchor = Attachment.OnSide(bounds, port.Side, port.Offset);
            if (!viewport.Contains(anchor.Position))
                continue;
            var mark = new Mark(key, owner, anchor, port.Fill ?? stroke, port.Radius);
            index.Add(key, count);
            if (count == markers.Count)
            {
                markers.Add(mark);
                changed = true;
            }
            else if (markers[count] != mark)
            {
                markers[count] = mark;
                changed = true;
            }
            count++;
        }
    }

    internal void End()
    {
        if (count < markers.Count)
        {
            markers.RemoveRange(count, markers.Count - count);
            changed = true;
        }
        if (!changed && visibleCount == index.Count)
            return;
        visibleCount = index.Count;
        using var drawing = Visual.RenderOpen();
        foreach (var mark in markers)
        {
            if (index.ContainsKey(mark.Key))
                drawing.DrawEllipse(mark.Fill, Outline, mark.Anchor.Position, mark.Radius, mark.Radius);
        }
    }

    internal Attachment? Find(EndpointKey key) =>
        index.TryGetValue(key, out var i) ? markers[i].Anchor : null;

    internal PortHit? Hit(Point point, UIElement? onTop)
    {
        PortHit? result = null;
        double best = double.PositiveInfinity;
        for (int i = count - 1; i >= 0; i--)
        {
            var mark = markers[i];
            if (onTop != null && mark.Owner != onTop)
                continue;
            var distance = (point - mark.Anchor.Position).LengthSquared;
            var radius = mark.Radius + 3;
            if (distance > radius * radius || distance >= best || !index.ContainsKey(mark.Key)
                || !mark.Owner.IsEnabled || !mark.Owner.IsHitTestVisible)
                continue;
            result = new PortHit(mark.Owner, mark.Key.Port);
            best = distance;
        }
        return result;
    }
}
