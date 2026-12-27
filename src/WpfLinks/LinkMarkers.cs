// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

/// <summary>A symbol at a logical end of a connection.</summary>
public enum LinkMarker
{
    /// <summary>No symbol.</summary>
    None,
    /// <summary>A triangle pointing toward the port.</summary>
    Arrow,
    /// <summary>An open circle.</summary>
    Ring,
    /// <summary>A solid circle.</summary>
    Dot,
    /// <summary>A filled diamond.</summary>
    Diamond
}

public sealed partial class LinkAppearance
{
    /// <summary>Gets or sets the marker at the logical source.</summary>
    public LinkMarker StartMarker { get; set; }
    /// <summary>Gets or sets the marker at the logical destination.</summary>
    public LinkMarker EndMarker { get; set; }
    /// <summary>Gets or sets the preferred marker length in device-independent units.</summary>
    public double MarkerSize { get; set; } = 12;
    /// <summary>Gets or sets whether to draw a dashed stroke.</summary>
    public bool Dashed { get; set; }
}

internal readonly record struct EndStyle(LinkMarker Start, LinkMarker End, double Size,
    double StartRadius, double EndRadius, bool Dashed)
{
    internal bool HasSymbols => Start != LinkMarker.None || End != LinkMarker.None;
}

internal readonly record struct MarkerPlacement(LinkMarker Kind, Point Tip, Vector Inward, double Size)
{
    internal Point Base => Tip + Inward * Size;
    internal Point Center => Tip + Inward * (Size / 2);

    internal Geometry Shape()
    {
        double radius = Size / 2;
        if (Kind == LinkMarker.Dot)
            return Frozen(new EllipseGeometry(Center, radius, radius));
        if (Kind == LinkMarker.Ring)
        {
            var ring = new GeometryGroup { FillRule = FillRule.EvenOdd };
            ring.Children.Add(new EllipseGeometry(Center, radius, radius));
            ring.Children.Add(new EllipseGeometry(Center, radius * .59, radius * .59));
            return Frozen(ring);
        }
        var across = new Vector(-Inward.Y, Inward.X) * (radius * .85);
        var path = new StreamGeometry();
        using (var context = path.Open())
        {
            context.BeginFigure(Tip, true, true);
            if (Kind == LinkMarker.Diamond)
            {
                context.LineTo(Center + across, true, false);
                context.LineTo(Base, true, false);
                context.LineTo(Center - across, true, false);
            }
            else
            {
                context.LineTo(Base + across, true, false);
                context.LineTo(Base - across, true, false);
            }
        }
        return Frozen(path);

        static Geometry Frozen(Geometry value)
        {
            value.Freeze();
            return value;
        }
    }
}

internal readonly record struct DecoratedStroke(StreamGeometry Stroke, Geometry? Start, Geometry? End)
{
    internal static DecoratedStroke Create(StreamGeometry path, MeasuredPath length, EndStyle style)
    {
        var from = length.At(0);
        var to = length.At(length.Length);
        int count = (style.Start == LinkMarker.None ? 0 : 1) + (style.End == LinkMarker.None ? 0 : 1);
        double room = Math.Min(length.Length, (to.Point - from.Point).Length) -
            style.StartRadius - style.EndRadius - 2 * count - 2;
        if (count == 0 || room < 4 * count)
            return new(path, null, null);

        double size = Math.Min(room / count, Compatibility.Clamp(style.Size, 4, 80));
        var first = Place(style.Start, style.StartRadius, from.Point, from.Direction, true);
        var last = Place(style.End, style.EndRadius, to.Point, -to.Direction, false);
        if (first == null && last == null)
            return new(path, null, null);
        double low = first == null ? 0 : style.StartRadius + 2 + first.Value.Size;
        double high = length.Length - (last == null ? 0 : style.EndRadius + 2 + last.Value.Size);
        return new(length.Trim(low, high, first?.Base, last?.Base), first?.Shape(), last?.Shape());

        MarkerPlacement? Place(LinkMarker kind, double radius, Point end, Vector inward, bool start)
        {
            if (kind == LinkMarker.None)
                return null;
            double offset = radius + 2;
            double usable = Math.Min(size, length.StraightRun(start) - offset);
            return usable < 4 ? null : new MarkerPlacement(kind, end + inward * offset, inward, usable);
        }
    }
}
