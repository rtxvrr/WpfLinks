// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task CustomMarkersPreserveCornersAndSkipOnlyTheEndWithoutRoom() => WithWindow(_ =>
    {
        foreach (bool reversed in new[] { false, true })
        {
            Point[] points = [new(10, 30), new(17, 30), new(26, 30), new(26, 130), new(183, 130), new(183, 122)];
            if (reversed)
                Array.Reverse(points);
            var route = new LinkRoute(points[0], points[0], points[^1], points[^1]) { Custom = new(points) };
            var art = DecoratedStroke.Create(route.Geometry(), new MeasuredPath(route),
                new EndStyle(LinkMarker.Arrow, LinkMarker.Arrow, 24, 5, 5, false));
            var fits = reversed ? art.End : art.Start;
            Assert.NotNull(fits);
            Assert.Null(reversed ? art.Start : art.End);
            Assert.Equal(9, fits.Bounds.Width, 4);
            var line = new MeasuredPath(art.Stroke);
            Assert.Equal(4, line.Count);
            for (int i = 1; i < line.Count; ++i)
            {
                var delta = line[i] - line[i - 1];
                Assert.True(Math.Abs(delta.X) < .001 || Math.Abs(delta.Y) < .001, "A marker cut across a corner.");
            }
        }
    });

    [Fact]
    public Task MeasuresOpenCurvesAndKeepsBothMarkersOutsideThePorts() => WithWindow(_ =>
    {
        foreach (var shape in Enum.GetValues<LinkShape>())
        foreach (var scale in new[] { 1.0, 2.0 })
        foreach (var reverse in new[] { false, true })
        {
            var a = new Attachment(new Point(20, 10), new(1, 0));
            var b = new Attachment(new Point(200 * scale, 120 * scale), new(-1, 0));
            var route = LinkRoute.Create(reverse ? b : a, reverse ? a : b, shape, .78);
            var path = route.Geometry();
            var measured = new MeasuredPath(route);
            var native = new MeasuredPath(path);
            Assert.True(measured.Length > 0);
            Assert.InRange(Math.Abs(measured.Length - native.Length), 0, .6);
            Assert.True(path.IsFrozen);
            Assert.False(PathGeometry.CreateFromGeometry(path).Figures[0].IsFilled);
            foreach (var kind in new[] { LinkMarker.Arrow, LinkMarker.Diamond, LinkMarker.Dot, LinkMarker.Ring })
            {
                double radius = 6 * scale;
                var style = new EndStyle(kind, kind, 12 * scale, radius, radius, false);
                var art = DecoratedStroke.Create(path, measured, style);
                Assert.NotNull(art.Start);
                Assert.NotNull(art.End);
                var trimmed = new MeasuredPath(art.Stroke);
                Assert.True(trimmed.Length < measured.Length);
                var startsAt = trimmed.At(0).Point;
                var endsAt = trimmed.At(trimmed.Length).Point;
                Check(art.Start, route.Start, route.At(.0001), startsAt);
                Check(art.End, route.End, route.At(.9999), endsAt);
                void Check(Geometry marker, Point endpoint, Point neighbor, Point cut)
                {
                    Assert.True(marker.IsFrozen);
                    Assert.Equal(IntersectionDetail.Empty,
                        marker.FillContainsWithDetail(new EllipseGeometry(endpoint, radius, radius)));
                    var actual = cut - endpoint;
                    var tangent = neighbor - endpoint;
                    actual.Normalize();
                    tangent.Normalize();
                    Assert.InRange(actual * tangent, .996, 1.001);
                    Assert.InRange(Math.Abs((cut - endpoint).Length - (radius + 2 + style.Size)), 0, .02);
                }
            }
        }
        var shortRoute = LinkRoute.Create(new Attachment(new(10, 10), new(1, 0)),
            new Attachment(new(27, 10), new(-1, 0)), LinkShape.Straight, .5);
        var tiny = shortRoute.Geometry();
        var result = DecoratedStroke.Create(tiny, new MeasuredPath(shortRoute),
            new EndStyle(LinkMarker.Ring, LinkMarker.Arrow, 16, 6, 6, true));
        Assert.Null(result.Start);
        Assert.Null(result.End);
        Assert.Same(tiny, result.Stroke);
    });
}
