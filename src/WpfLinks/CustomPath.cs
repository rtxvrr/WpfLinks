// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks;

internal sealed class CustomPath(Point[] points)
{
    internal int Segments => points.Length - 1;
    internal Point this[int index] => points[index];
    internal Point At(double time)
    {
        if (time <= 0)
            return points[0];
        if (time >= 1)
            return points[Segments];
        double position = time * Segments;
        int i = (int)position;
        return points[i] + (points[i + 1] - points[i]) * (position - i);
    }

    internal void Draw(StreamGeometryContext context)
    {
        for (int i = 1; i < points.Length; ++i)
            context.LineTo(points[i], true, false);
    }

    internal static CustomPath? Build(RouteBuilder builder, Link link, RouteRequest request, out RouteResult result)
    {
        result = RouteResult.Rejected;
        if (request.Start == request.End || !request.Bounds.Contains(request.Start) || !request.Bounds.Contains(request.End))
            return null;
        try
        {
            var intermediate = builder(link, request);
            if (intermediate == null)
            {
                result = RouteResult.Automatic;
                return null;
            }
            var vertices = new List<Point> { request.Start };
            int count = 0;
            foreach (var point in intermediate)
            {
                if (++count > 2048 || !Compatibility.IsFinite(point.X) || !Compatibility.IsFinite(point.Y) ||
                    !request.Bounds.Contains(point))
                    return null;
                if (vertices[vertices.Count - 1] != point)
                    vertices.Add(point);
            }
            if (vertices[vertices.Count - 1] != request.End)
                vertices.Add(request.End);
            result = RouteResult.Custom;
            return new CustomPath(vertices.ToArray());
        }
        catch (Exception ex) when (ex is not (OutOfMemoryException or StackOverflowException or AccessViolationException))
        {
            return null;
        }
    }
}

internal sealed partial class LinkSession
{
    internal RouteRequest? RouteRequestFor(Link link) => overlay.RequestFor(link);
    internal RouteResult RouteResultFor(Link link) => overlay.ResultFor(link);
}

internal sealed partial class LinkAdorner
{
    internal RouteRequest? RequestFor(Link link)
    {
        EnsureFresh();
        return lines.GetValueOrDefault(projection.OwnerOf(link))?.Request;
    }

    internal RouteResult ResultFor(Link link)
    {
        EnsureFresh();
        return lines.GetValueOrDefault(projection.OwnerOf(link))?.Result ?? RouteResult.Hidden;
    }

#if !NETFRAMEWORK
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        RequestRefresh();
    }
#endif

    private double PixelsPerDip()
    {
#if NETFRAMEWORK
        return PresentationSource.FromVisual(host)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
#else
        return VisualTreeHelper.GetDpi(host).PixelsPerDip;
#endif
    }

    private sealed partial class Line
    {
        private CustomPath? custom;
        private Link? routed;
        internal RouteRequest? Request { get; private set; }
        internal RouteResult Result { get; private set; } = RouteResult.Automatic;

        internal void ResetRouting()
        {
            Request = null;
            Result = RouteResult.Automatic;
            custom = null;
            routed = null;
        }

        internal LinkRoute RouteWith(RouteBuilder builder, Link link, RouteRequest request, LinkRoute fallback)
        {
            if (Request != request || !ReferenceEquals(link, routed))
            {
                custom = CustomPath.Build(builder, link, request, out var result);
                Result = result;
                Request = request;
                routed = link;
            }
            return custom == null ? fallback : new LinkRoute(request.Start, request.Start, request.End, request.End)
                { Custom = custom };
        }
    }
}
