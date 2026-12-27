// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks;

// Curves use adaptive sampling. A custom polyline already contains the exact turns.
internal sealed class MeasuredPath
{
    internal readonly record struct Sample(Point Point, Vector Direction);
    private readonly List<Point> points = [];
    private readonly bool polyline;
    private readonly List<double> offsets = [];
    internal int Count => points.Count;
    internal Point this[int index] => points[index];
    internal double Length => offsets.Count == 0 ? 0 : offsets[offsets.Count - 1];

    internal MeasuredPath(LinkRoute route)
    {
        if (route.Custom is { } custom)
        {
            polyline = true;
            for (int i = 0; i <= custom.Segments; ++i)
                Add(custom[i]);
            return;
        }
        int count = route.MeasurementPieces;
        Add(route.Start);
        for (int i = 0; i < count; ++i)
        {
            double from = (double)i / count, to = (double)(i + 1) / count;
            SamplePiece(route, from, to, route.At(from), route.At(to), 0);
        }
    }

    private void SamplePiece(LinkRoute route, double low, double high, Point a, Point b, int depth)
    {
        double middle = (low + high) / 2;
        var point = route.At(middle);
        var chord = b - a;
        double scale = chord.LengthSquared;
        var factor = scale < .000001 ? 0 : Compatibility.Clamp((point - a) * chord / scale, 0, 1);
        if (depth < 10 && (point - (a + chord * factor)).LengthSquared > .025 * .025)
        {
            SamplePiece(route, low, middle, a, point, depth + 1);
            SamplePiece(route, middle, high, point, b, depth + 1);
        }
        else
            Add(b);
    }

    internal MeasuredPath(Geometry geometry)
    {
        // WPF's flattening pass omits figures marked as stroke-only.
        var copy = PathGeometry.CreateFromGeometry(geometry);
        if (copy.IsFrozen || copy.Figures.IsFrozen || ReferenceEquals(copy, geometry))
            copy = copy.Clone();
        foreach (var item in copy.Figures)
            item.IsFilled = true;
        var path = copy.GetFlattenedPathGeometry(.025, ToleranceType.Absolute);
        if (path.Figures.Count != 1)
            return;
        var figure = path.Figures[0];
        Add(figure.StartPoint);
        foreach (var segment in figure.Segments)
        {
            if (segment is LineSegment line)
                Add(line.Point);
            else if (segment is PolyLineSegment poly)
                foreach (var point in poly.Points)
                    Add(point);
        }
    }

    private void Add(Point point)
    {
        double advance = points.Count == 0 ? 0 : (point - points[points.Count - 1]).Length;
        if (points.Count > 0 && advance < .000001)
            return;
        offsets.Add(Length + advance);
        points.Add(point);
    }

    internal Sample At(double distance)
    {
        if (points.Count < 2)
            return new(points.Count == 1 ? points[0] : default, new Vector(1, 0));
        distance = Compatibility.Clamp(distance, 0, Length);
        int next = offsets.BinarySearch(distance);
        next = Math.Max(1, next < 0 ? ~next : next);
        var delta = points[next] - points[next - 1];
        var unit = delta / delta.Length;
        return new(points[next - 1] + unit * (distance - offsets[next - 1]), unit);
    }

    internal double StraightRun(bool start)
    {
        if (!polyline || Count < 2)
            return Length;
        int i = start ? 0 : Count - 1, step = start ? 1 : -1;
        var direction = points[i + step] - points[i];
        direction.Normalize();
        double run = 0;
        for (; i + step >= 0 && i + step < Count; i += step)
        {
            var next = points[i + step] - points[i];
            if (next * direction <= 0 || Math.Abs(Vector.CrossProduct(direction, next)) > .000001)
                break;
            run += next.Length;
        }
        return run;
    }

    internal StreamGeometry Trim(double low, double high, Point? start, Point? end)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(start ?? At(low).Point, false, false);
            for (int i = 1; i < points.Count - 1; i++)
                if (offsets[i] > low && offsets[i] < high)
                    context.LineTo(points[i], true, true);
            context.LineTo(end ?? At(high).Point, true, true);
        }
        geometry.Freeze();
        return geometry;
    }
}
