// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks;

/// <summary>Specifies the path between two link endpoints.</summary>
public enum LinkShape
{
    /// <summary>A cubic Bézier curve guided by the endpoint directions.</summary>
    Bezier,

    /// <summary>A straight segment when the link has no lane offset.</summary>
    Straight
}

internal readonly record struct Attachment(Point Position, Vector Outward)
{
    public static Attachment OnSide(Anchor anchor, Dock side, double offset)
    {
        var (origin, tangent) = side switch
        {
            Dock.Left => (anchor.Origin, anchor.Vertical),
            Dock.Right => (anchor.Origin + anchor.Horizontal, anchor.Vertical),
            Dock.Top => (anchor.Origin, anchor.Horizontal),
            Dock.Bottom => (anchor.Origin + anchor.Vertical, anchor.Horizontal),
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };

        var position = origin + tangent * Math.Clamp(offset, 0, 1);
        if (!anchor.IsValid)
            return new(position, default);

        var normal = new Vector(-tangent.Y, tangent.X);
        normal.Normalize();
        if (normal * (position - anchor.Center) < 0)
            normal = -normal;
        return new(position, normal);
    }

    public static Attachment Automatic(Anchor anchor, Point toward)
    {
        var position = anchor.EdgeToward(toward);
        var ray = position - anchor.Center;
        if (!anchor.IsValid || ray.LengthSquared == 0)
            return new(position, default);

        // A tangent along the center ray would make both handles collinear.
        var x = Vector.CrossProduct(ray, anchor.Vertical);
        var y = Vector.CrossProduct(anchor.Horizontal, ray);
        var side = Math.Abs(x) >= Math.Abs(y) ? anchor.Vertical : anchor.Horizontal;
        var normal = new Vector(-side.Y, side.X);
        normal.Normalize();
        return new(position, normal * ray < 0 ? -normal : normal);
    }
}

internal readonly record struct LinkRoute(Point Start, Point Control1, Point Control2, Point End)
{
    private bool IsLine => Control1 == Start && Control2 == End;

    public static LinkRoute Create(Attachment start, Attachment end, LinkShape shape,
        double curvature, double lane = 0)
    {
        var a = start.Position;
        var b = end.Position;
        var chord = b - a;
        var length = chord.Length;
        if (length == 0 || (shape == LinkShape.Straight && lane == 0))
            return new(a, a, b, b);

        // Each control point contributes 3/8 of the displacement at the midpoint.
        var shift = new Vector(-chord.Y, chord.X) * (lane / length * (4.0 / 3));
        if (shape == LinkShape.Straight)
            return new(a, a + chord / 3 + shift, b - chord / 3 + shift, b);

        var reach = length * curvature;
        return new(a, a + start.Outward * reach + shift, b + end.Outward * reach + shift, b);
    }

    public StreamGeometry Geometry()
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(Start, isFilled: false, isClosed: false);
            if (IsLine)
                context.LineTo(End, isStroked: true, isSmoothJoin: false);
            else
                context.BezierTo(Control1, Control2, End, isStroked: true, isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    public Point At(double t)
    {
        if (IsLine)
            return Start + (End - Start) * t;

        var u = 1 - t;
        return Start + (Control1 - Start) * (3 * u * u * t)
            + (Control2 - Start) * (3 * u * t * t) + (End - Start) * (t * t * t);
    }
}
