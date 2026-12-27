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
        Rect viewport, Brush? paper = null)
    {
        ids.Clear();
        for (int i = 0; i < ports.Count; i++)
        {
            var port = ports[i];
            if (Compatibility.IsBlank(port.Id))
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
            marker.Update(owner, position, paper == null ? port.Fill ?? stroke : stroke, port.Radius, paper, port.Symbol);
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

    internal double Clearance(EndpointKey key) => markers.TryGetValue(key, out var item) ? item.Clearance : 0;

    internal void Highlight(LinkHints? hints, LinkDraft? draft)
    {
        foreach (var (key, marker) in markers)
            marker.Highlight(key, marker.Owner.IsEnabled && marker.Owner.IsHitTestVisible ? hints : null, draft);
    }

    internal LinkValidation? Hint(EndpointKey key) => markers.GetValueOrDefault(key)?.Result;

    internal PortHit? Hit(Point point, UIElement? onTop, bool includeBody = false, double minimumRadius = 0)
    {
        PortHit? result = null;
        double best = double.PositiveInfinity;
        foreach (var (key, marker) in markers)
        {
            if (onTop != null && marker.Owner != onTop)
                continue;
            var distance = (point - marker.Anchor.Position).LengthSquared;
            var radius = Math.Max(marker.Radius + 3, minimumRadius);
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
        private static readonly Pen Eligible = Ring(Brushes.SeaGreen);
        private static readonly Pen Rejected = Ring(Brushes.IndianRed);
        private static readonly Pen Selected = Ring(Brushes.DarkOrange);
        private LinkHints? snapshot;
        private Pen? ring;
        internal LinkValidation? Result { get; private set; }

        private static Pen Ring(Brush brush)
        {
            var pen = new Pen(brush, 2);
            pen.Freeze();
            return pen;
        }

        internal void Highlight(EndpointKey key, LinkHints? hints, LinkDraft? draft)
        {
            if (ReferenceEquals(snapshot, hints))
                return;
            snapshot = hints;
            Result = hints?.Check(draft!.Propose(key));
            var next = Result == null ? null : key == draft!.Fixed ? Selected :
                Result.IsAllowed ? Eligible : Rejected;
            if (next != ring)
            {
                ring = next;
                Draw();
            }
        }

        internal readonly DrawingVisual Visual = new();
        internal UIElement Owner { get; private set; } = null!;
        internal Attachment Anchor { get; private set; }
        internal double Radius { get; private set; }
        internal bool Current { get; set; }
        internal double Clearance => symbol == null || paper != null ? Radius : Math.Sqrt(2) * Radius;
        private Brush? fill, paper;
        private bool unavailable;
        private Geometry? symbol;
        private Rect symbolBounds;

        internal void Update(UIElement owner, Attachment anchor, Brush brush, double radius, Brush? background,
            Geometry? shape)
        {
            Current = true;
            Owner = owner;
            if (Anchor.Position != anchor.Position)
                Visual.Offset = (Vector)anchor.Position;
            Anchor = anchor;
            bool disabled = !owner.IsEnabled || !owner.IsHitTestVisible;
            var bounds = shape?.Bounds ?? Rect.Empty;
            if (Radius == radius && fill == brush && paper == background && disabled == unavailable &&
                symbol == shape && symbolBounds.Equals(bounds))
                return;
            symbol = shape;
            symbolBounds = bounds;
            unavailable = disabled;
            paper = background;
            Radius = radius;
            fill = brush;
            Draw();
        }

        private void Draw()
        {
            using var drawing = Visual.RenderOpen();
            if (paper != null)
            {
                double outer = Radius + 3;
                var edge = new Pen(fill, 2);
                var box = new Rect(-outer, -outer, 2 * outer, 2 * outer);
                drawing.DrawEllipse(paper, null, default, outer + 2, outer + 2);
                if (unavailable || ring == Rejected)
                {
                    if (unavailable)
                    {
                        edge.DashStyle = DashStyles.Dot;
                        drawing.DrawRectangle(paper, edge, box);
                    }
                    else
                    {
                        drawing.DrawEllipse(paper, edge, default, outer, outer);
                        drawing.DrawLine(edge, box.BottomLeft, box.TopRight);
                    }
                    return;
                }
                drawing.DrawEllipse(fill, null, default, Radius, Radius);
                if (ring == Selected)
                    drawing.DrawRectangle(null, edge, box);
                else if (ring == Eligible)
                    drawing.DrawEllipse(null, edge, default, outer, outer);
                return;
            }
            if (symbol != null && symbolBounds.Width > 0 && symbolBounds.Height > 0 &&
                Compatibility.IsFinite(symbolBounds.Width) && Compatibility.IsFinite(symbolBounds.Height))
            {
                double scale = 2 * Radius / Math.Max(symbolBounds.Width, symbolBounds.Height);
                var center = symbolBounds.TopLeft + (symbolBounds.BottomRight - symbolBounds.TopLeft) * .5;
                drawing.PushTransform(new MatrixTransform(scale, 0, 0, scale, -center.X * scale, -center.Y * scale));
                drawing.DrawGeometry(fill, new Pen(Outline.Brush, Outline.Thickness / scale), symbol);
                drawing.Pop();
            }
            else
                drawing.DrawEllipse(fill, Outline, default, Radius, Radius);
            if (ring == null)
                return;
            double r = Radius + 2.5;
            drawing.DrawEllipse(null, ring, default, r, r);
            if (ring == Rejected)
                drawing.DrawLine(ring, new Point(-r * .7, r * .7), new Point(r * .7, -r * .7));
        }
    }
}
