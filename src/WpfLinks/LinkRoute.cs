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
    Straight,

    /// <summary>A single arch on one side of the chord.</summary>
    Arc,

    /// <summary>A smooth wave with a crest and a trough.</summary>
    Wave,

    /// <summary>Horizontal and vertical runs joined by rounded corners.</summary>
    RoundedStep
}

internal readonly record struct Attachment(Point Position, Vector Outward)
{
    public static Attachment OnSide(Anchor anchor, Dock side, double offset)
    {
        var origin = side switch
        {
            Dock.Left or Dock.Top => anchor.Origin,
            Dock.Right => anchor.Origin + anchor.Horizontal,
            Dock.Bottom => anchor.Origin + anchor.Vertical,
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        var tangent = side is Dock.Left or Dock.Right ? anchor.Vertical : anchor.Horizontal;
        var position = origin + tangent * Compatibility.Clamp(offset, 0, 1);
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
    private Step? Steps { get; init; }
    internal CustomPath? Custom { get; init; }
    internal int MeasurementPieces => Custom?.Segments ?? (Steps != null ? 10 : IsLine ? 1 : 4);
    private bool IsLine => Steps is null && Control1 == Start && Control2 == End;

    public static LinkRoute Create(Attachment start, Attachment end, LinkShape shape,
        double curvature, double lane = 0, Size? surface = null)
    {
        var a = start.Position;
        var b = end.Position;
        var chord = b - a;
        var length = chord.Length;
        if (length == 0 || (shape == LinkShape.Straight && lane == 0))
            return new(a, a, b, b);

        var normal = new Vector(-chord.Y, chord.X) / length;
        if (shape == LinkShape.RoundedStep)
        {
            var horizontal = Math.Abs(chord.X) >= Math.Abs(chord.Y);
            var rise = horizontal ? chord.Y : chord.X;
            var bulge = Math.Max(0, length * curvature * 0.4 - Math.Abs(rise));
            var middle = a + chord * 0.5 + normal * lane;
            if (horizontal)
                middle.Y += bulge;
            else
                middle.X += bulge;

            middle = Fit(a + chord / 2, middle, surface);
            var radius = length * curvature * 0.15;
            return new(a, a, b, b)
            {
                Steps = new(StepHalf.Create(a, middle, horizontal, radius),
                    StepHalf.Create(middle, b, horizontal, radius))
            };
        }

        // Each control point contributes 3/8 of the displacement at the midpoint.
        var shift = normal * (lane * (4.0 / 3));
        if (shape == LinkShape.Straight)
            return new(a, Fit(a + chord / 3, a + chord / 3 + shift, surface),
                Fit(b - chord / 3, b - chord / 3 + shift, surface), b);
        if (shape is LinkShape.Arc or LinkShape.Wave)
        {
            var bend = normal * (length * curvature * (shape == LinkShape.Wave ? 0.75 : 0.5));
            return new(a, Fit(a + chord / 3, a + chord / 3 + shift + bend, surface),
                Fit(b - chord / 3, b - chord / 3 + shift + (shape == LinkShape.Wave ? -bend : bend), surface), b);
        }

        var reach = length * curvature;
        return new(a, Fit(a, a + start.Outward * reach + shift, surface),
            Fit(b, b + end.Outward * reach + shift, surface), b);
    }

    // Compress only the outer half of the available space. A hard clamp would stack
    // adjacent lanes on the same border and make them impossible to select individually.
    private static Point Fit(Point origin, Point handle, Size? surface)
    {
        if (surface is not { } size)
            return handle;
        return new Point(Along(origin.X, handle.X, size.Width), Along(origin.Y, handle.Y, size.Height));

        static double Along(double start, double value, double extent)
        {
            var room = value < start ? start : extent - start;
            var distance = Math.Abs(value - start);
            if (room <= 0 || distance == 0)
                return start;
            if (distance <= room / 2)
                return value;
            return start + (value < start ? -room : room) * (1 - room / (4 * distance));
        }
    }

    internal bool CanMorphTo(LinkRoute target) =>
        Start == target.Start && End == target.End && Steps == null && target.Steps == null &&
        Custom == null && target.Custom == null;

    internal LinkRoute MorphTo(LinkRoute target, double progress) => new(Start,
        Control1 + (target.Control1 - Control1) * progress,
        Control2 + (target.Control2 - Control2) * progress, End);

    public StreamGeometry Geometry()
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(Start, isFilled: false, isClosed: false);
            if (Custom != null)
                Custom.Draw(context);
            else if (Steps is { } steps)
            {
                steps.First.Draw(context);
                steps.Second.Draw(context);
            }
            else if (IsLine)
                context.LineTo(End, isStroked: true, isSmoothJoin: false);
            else
                context.BezierTo(Control1, Control2, End, isStroked: true, isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    public Point At(double t)
    {
        if (Custom != null)
            return Custom.At(t);
        if (Steps is { } steps)
            return t <= 0.5 ? steps.First.At(2 * t) : steps.Second.At(2 * t - 1);
        if (IsLine)
            return Start + (End - Start) * t;

        var u = 1 - t;
        return Start + (Control1 - Start) * (3 * u * u * t)
            + (Control2 - Start) * (3 * u * t * t) + (End - Start) * (t * t * t);
    }

    private sealed record Step(StepHalf First, StepHalf Second)
    {
#if NET35
        public bool Equals(Step? other) => other is not null && First == other.First && Second == other.Second;
        public override int GetHashCode() => unchecked(First.GetHashCode() * 397 ^ Second.GetHashCode());
#endif
    }

    // Each half has three straight runs and two quadratic corners.
    private readonly record struct StepHalf(Point Start, Point Corner1, Point Corner2,
        Point End, Vector Run, Vector Turn)
    {
        public static StepHalf Create(Point start, Point end, bool horizontal, double radius)
        {
            var delta = end - start;
            var axis = horizontal ? new Vector(delta.X, 0) : new Vector(0, delta.Y);
            var cross = delta - axis;
            var first = start + axis * 0.5;
            var second = end - axis * 0.5;
            var r = Math.Min(radius, Math.Min(axis.Length, cross.Length) * 0.5);
            if (r == 0)
                return new(start, first, second, end, default, default);
            return new(start, first, second, end, axis / axis.Length * r, cross / cross.Length * r);
        }

        public void Draw(StreamGeometryContext context)
        {
            context.LineTo(Corner1 - Run, true, false);
            context.QuadraticBezierTo(Corner1, Corner1 + Turn, true, true);
            context.LineTo(Corner2 - Turn, true, true);
            context.QuadraticBezierTo(Corner2, Corner2 + Run, true, true);
            context.LineTo(End, true, true);
        }

        public Point At(double t)
        {
            var u = t * 5;
            return u switch
            {
                < 1 => Lerp(Start, Corner1 - Run, u),
                < 2 => Quadratic(Corner1 - Run, Corner1, Corner1 + Turn, u - 1),
                < 3 => Lerp(Corner1 + Turn, Corner2 - Turn, u - 2),
                < 4 => Quadratic(Corner2 - Turn, Corner2, Corner2 + Run, u - 3),
                _ => Lerp(Corner2 + Run, End, u - 4)
            };
        }

        private static Point Lerp(Point a, Point b, double t) => a + (b - a) * t;

        private static Point Quadratic(Point a, Point b, Point c, double t) =>
            Lerp(Lerp(a, b, t), Lerp(b, c, t), t);
    }
}
