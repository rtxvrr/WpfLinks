// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

internal readonly record struct PortHit(UIElement Owner, string? PortId);

internal sealed class PortScene
{
    private static readonly Pen Outline = CreateOutline();
    private readonly Dictionary<EndpointKey, Marker> markers = [];
    private readonly List<EndpointKey> stale = [];
    private readonly HashSet<string> ids = new(StringComparer.Ordinal);

    internal DrawingVisual Visual { get; } = new();

    private static Pen CreateOutline()
    {
        var pen = new Pen(Brushes.White, 1.6);
        pen.Freeze();
        return pen;
    }

    internal void Begin()
    {
        foreach (var marker in markers.Values)
            marker.Current = false;
    }

    // Structural changes get a full pass. During a transform only the affected
    // endpoints call Update, including those moving into or out of a viewport.
    internal void Update(UIElement owner, string id, Anchor? bounds, PortCollection ports, Brush stroke,
        Rect viewport)
    {
        ids.Clear();
        for (int i = 0; i < ports.Count; i++)
        {
            var port = ports[i];
            if (string.IsNullOrWhiteSpace(port.Id))
                continue;
            var key = new EndpointKey(id, port.Id);
            var position = bounds.HasValue ? Attachment.OnSide(bounds.Value, port.Side, port.Offset) : default;
            if (!ids.Add(port.Id) || !bounds.HasValue || !viewport.Contains(position.Position))
            {
                Remove(key);
                continue;
            }
            if (!markers.TryGetValue(key, out var marker))
            {
                marker = new Marker();
                markers.Add(key, marker);
                Visual.Children.Add(marker.Visual);
            }
            marker.Update(owner, position, port.Fill ?? stroke, port.Radius);
        }
    }

    internal void End()
    {
        foreach (var (key, marker) in markers)
            if (!marker.Current)
                stale.Add(key);
        foreach (var key in stale)
            Remove(key);
        stale.Clear();
    }

    private void Remove(EndpointKey key)
    {
        if (markers.Remove(key, out var marker))
            Visual.Children.Remove(marker.Visual);
    }

    internal Attachment? Find(EndpointKey key) => markers.GetValueOrDefault(key)?.Anchor;

    internal PortHit? Hit(Point point, UIElement? onTop, bool includeBody = false)
    {
        PortHit? result = null;
        double best = double.PositiveInfinity;
        foreach (var (key, marker) in markers)
        {
            if (onTop != null && marker.Owner != onTop)
                continue;
            var distance = (point - marker.Anchor.Position).LengthSquared;
            var radius = marker.Radius + 3;
            if ((!includeBody && distance > radius * radius) || distance > best ||
                !marker.Owner.IsEnabled || !marker.Owner.IsHitTestVisible)
                continue;
            result = new PortHit(marker.Owner, key.Port);
            best = distance;
        }
        return result;
    }

    private sealed class Marker
    {
        internal readonly DrawingVisual Visual = new();
        internal UIElement Owner { get; private set; } = null!;
        internal Attachment Anchor { get; private set; }
        internal double Radius { get; private set; }
        internal bool Current { get; set; }
        private Brush? fill;

        internal void Update(UIElement owner, Attachment anchor, Brush brush, double radius)
        {
            Current = true;
            Owner = owner;
            if (Anchor.Position != anchor.Position)
                Visual.Offset = (Vector)anchor.Position;
            Anchor = anchor;
            if (Radius == radius && fill == brush)
                return;
            Radius = radius;
            fill = brush;
            using var drawing = Visual.RenderOpen();
            drawing.DrawEllipse(brush, Outline, default, radius, radius);
        }
    }
}
