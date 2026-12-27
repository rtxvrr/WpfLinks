// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public class LinkRouteTests
{
    [Theory]
    [InlineData(LinkShape.Arc)]
    [InlineData(LinkShape.Bezier)]
    [InlineData(LinkShape.Straight)]
    [InlineData(LinkShape.Wave)]
    [InlineData(LinkShape.RoundedStep)]
    public void KeepsDenseCurvesWithinTheSurface(LinkShape shape)
    {
        var start = new Attachment(new Point(10, 12), new Vector(1, 0));
        var end = new Attachment(new Point(390, 12), new Vector(-1, 0));
        var size = new Size(400, 90);
        var one = LinkRoute.Create(start, end, shape, .7, -65, size);
        var two = LinkRoute.Create(start, end, shape, .7, -50, size);
        Assert.True(new Rect(size).Contains(one.Geometry().Bounds));
        Assert.True(new Rect(size).Contains(two.Geometry().Bounds));
        Assert.NotEqual(one.At(.5), two.At(.5));
    }

    [Theory]
    [InlineData(Dock.Left, 0, 0.25)]
    [InlineData(Dock.Right, 1, 0.25)]
    [InlineData(Dock.Top, 0.25, 0)]
    [InlineData(Dock.Bottom, 0.25, 1)]
    public void SideUsesLocalOffsetAndOutwardNormal(Dock side, double x, double y)
    {
        var anchor = new Anchor(new Point(12, 8), new Vector(30, 40), new Vector(20, -10));
        var attachment = Attachment.OnSide(anchor, side, 0.25);
        var tangent = side is Dock.Left or Dock.Right ? anchor.Vertical : anchor.Horizontal;

        Assert.Equal(anchor.Origin + anchor.Horizontal * x + anchor.Vertical * y, attachment.Position);
        Assert.Equal(1, attachment.Outward.Length, 10);
        Assert.Equal(0, attachment.Outward * tangent, 10);
        Assert.True(attachment.Outward * (attachment.Position - anchor.Center) > 0);
    }

    [Fact]
    public void AutomaticUsesCenterRayAndHandlesZeroDirection()
    {
        var anchor = new Anchor(new Point(0, 0), new Vector(80, 0), new Vector(0, 20));
        var attachment = Attachment.Automatic(anchor, new Point(100, 40));
        Assert.Equal(new Point(60, 20), attachment.Position);
        Assert.Equal(1, attachment.Outward.Length, 10);
        Assert.Equal(new Vector(0, 1), attachment.Outward);
        var other = new Anchor(new Point(130, 30), anchor.Horizontal, anchor.Vertical);
        var curved = LinkRoute.Create(Attachment.Automatic(anchor, other.Center),
            Attachment.Automatic(other, anchor.Center), LinkShape.Bezier, 0.42);
        Assert.NotEqual(0, Vector.CrossProduct(curved.Control1 - curved.Start, curved.End - curved.Start));
        Assert.Equal(new Attachment(anchor.Center, default), Attachment.Automatic(anchor, anchor.Center));
    }

    [Fact]
    public void BezierFollowsEndpointDirections()
    {
        var start = new Attachment(new Point(0, 0), new Vector(0, -1));
        var end = new Attachment(new Point(100, 0), new Vector(0, 1));
        var route = LinkRoute.Create(start, end, LinkShape.Bezier, 0.42);

        Assert.Equal(new Point(0, -42), route.Control1);
        Assert.Equal(new Point(100, 42), route.Control2);
        Assert.Equal(start.Position, route.At(0));
        Assert.Equal(end.Position, route.At(1));
        Assert.Equal(new Point(15.625, -11.8125), route.At(0.25));
    }

    [Theory]
    [InlineData(LinkShape.Bezier, -12)]
    [InlineData(LinkShape.Straight, 12)]
    [InlineData(LinkShape.Arc, 12)]
    [InlineData(LinkShape.Wave, 12)]
    [InlineData(LinkShape.RoundedStep, 12)]
    public void LaneMovesMidpointPerpendicularToChord(LinkShape shape, double lane)
    {
        var start = new Attachment(new Point(10, 10), new Vector(1, 0));
        var end = new Attachment(new Point(40, 50), new Vector(-1, 0));
        var original = LinkRoute.Create(start, end, shape, 0.42);
        var shifted = LinkRoute.Create(start, end, shape, 0.42, lane);

        Assert.Equal(start.Position, shifted.At(0));
        Assert.Equal(end.Position, shifted.At(1));
        var delta = shifted.At(0.5) - original.At(0.5);
        Assert.Equal(-0.8 * lane, delta.X, 10);
        Assert.Equal(0.6 * lane, delta.Y, 10);
    }

    [Fact]
    public void StraightHasLinearParameterAndFrozenGeometry()
    {
        var start = new Attachment(new Point(0, 0), new Vector(0, 1));
        var end = new Attachment(new Point(80, 40), new Vector(1, 0));
        var route = LinkRoute.Create(start, end, LinkShape.Straight, 0.42);

        Assert.Equal(new Point(20, 10), route.At(0.25));
        var geometry = route.Geometry();
        Assert.True(geometry.IsFrozen);
        Assert.Equal(new Rect(start.Position, end.Position), geometry.Bounds);
    }

    [Theory]
    [InlineData(LinkShape.Bezier)]
    [InlineData(LinkShape.Straight)]
    [InlineData(LinkShape.Arc)]
    [InlineData(LinkShape.Wave)]
    [InlineData(LinkShape.RoundedStep)]
    public void CoincidentEndpointsStayFinite(LinkShape shape)
    {
        var point = new Attachment(new Point(4, 6), new Vector(1, 0));
        var route = LinkRoute.Create(point, point, shape, 0.42, 12);
        Assert.Equal(point.Position, route.At(0.5));
        Assert.True(route.Geometry().IsFrozen);
    }

    [Fact]
    public void AlignedEndpointsShowDistinctProfiles()
    {
        var start = new Attachment(new Point(0, 0), new Vector(1, 0));
        var end = new Attachment(new Point(120, 0), new Vector(-1, 0));
        var arc = LinkRoute.Create(start, end, LinkShape.Arc, 0.42);
        var wave = LinkRoute.Create(start, end, LinkShape.Wave, 0.42);
        var step = LinkRoute.Create(start, end, LinkShape.RoundedStep, 0.42);

        Assert.True(arc.At(0.5).Y > arc.At(0.25).Y);
        Assert.True(wave.At(0.25).Y > 0);
        Assert.True(wave.At(0.75).Y < 0);
        Assert.Equal(0, wave.At(0.5).Y, 10);
        Assert.True(step.At(0.5).Y > 0);
        Assert.Equal(step.At(0.5).Y, step.At(0.45).Y);
        Assert.Equal(0, step.At(0.05).Y);
    }

    [Theory]
    [InlineData(LinkShape.Arc)]
    [InlineData(LinkShape.Wave)]
    [InlineData(LinkShape.RoundedStep)]
    public void SamplesFollowDrawnPathBetweenTransformedPorts(LinkShape shape)
    {
        var a = new Anchor(new Point(20, 40), new Vector(12, -16), new Vector(8, 24));
        var b = new Anchor(new Point(120, -60), new Vector(-20, 5), new Vector(9, 15));
        var start = Attachment.OnSide(a, Dock.Top, 0.25);
        var end = Attachment.OnSide(b, Dock.Right, 0.75);
        var route = LinkRoute.Create(start, end, shape, 0.42, 8);
        var geometry = route.Geometry();
        var pen = new Pen(Brushes.Black, 2);

        Assert.True(geometry.IsFrozen);
        Assert.Equal(start.Position, route.At(0));
        Assert.Equal(end.Position, route.At(1));
        for (var i = 1; i < 40; i++)
            Assert.True(geometry.StrokeContains(pen, route.At(i / 40.0)));
    }

    [Theory]
    [InlineData(LinkShape.Arc)]
    [InlineData(LinkShape.Wave)]
    [InlineData(LinkShape.RoundedStep)]
    public void CurvatureChangesThePath(LinkShape shape)
    {
        var start = new Attachment(new Point(0, 0), new Vector(0, 1));
        var end = new Attachment(new Point(0, 100), new Vector(0, -1));
        var flat = LinkRoute.Create(start, end, shape, 0);
        var curved = LinkRoute.Create(start, end, shape, 0.5);

        Assert.Equal(0, flat.At(0.25).X);
        Assert.NotEqual(0, curved.At(0.25).X);
    }
}
