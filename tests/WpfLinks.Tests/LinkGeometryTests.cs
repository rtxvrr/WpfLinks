// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using Xunit;

namespace WpfLinks.Tests;

public class LinkGeometryTests
{
    [Theory]
    [InlineData(80, 0, 0, 20)]
    [InlineData(0, 80, -20, 0)]
    [InlineData(40, 30, -15, 20)]
    [InlineData(80, 0, 30, 20)]
    [InlineData(-80, 0, 0, 20)]
    public void IntersectsTransformedSides(double hx, double hy, double vx, double vy)
    {
        var origin = new Point(11, -7);
        var horizontal = new Vector(hx, hy);
        var vertical = new Vector(vx, vy);
        var anchor = new Anchor(origin, horizontal, vertical);
        var center = origin + horizontal * 0.5 + vertical * 0.5;
        Assert.True(anchor.IsValid);
        Assert.Equal(center, anchor.Center);
        Assert.True(anchor.Contains(origin));
        Assert.True(anchor.Contains(origin + horizontal + vertical));
        Assert.False(anchor.Contains(center + horizontal * 0.51));

        var offset = horizontal * 0.5 - vertical * 0.25;
        foreach (var scale in new[] { 0.1, 1.0, 5.0 })
        {
            var edge = anchor.EdgeToward(center + offset * scale);
            Assert.InRange((edge - (center + offset)).Length, 0, 1e-9);
            Assert.True(anchor.Contains(edge));
        }

        var bottom = anchor.EdgeToward(center + vertical);
        Assert.InRange((bottom - (center + vertical * 0.5)).Length, 0, 1e-9);
        Assert.Equal(center, anchor.EdgeToward(center));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 0)]
    [InlineData(double.NaN, 1)]
    [InlineData(1, double.PositiveInfinity)]
    public void InvalidSidesHaveNoHitAndReturnFiniteFallback(double x, double y)
    {
        var anchor = new Anchor(new Point(5, 6), new Vector(2, 0), new Vector(x, y));
        Assert.False(anchor.IsValid);
        Assert.False(anchor.Contains(anchor.Origin));
        var fallback = anchor.EdgeToward(new Point(10, 10));
        Assert.Equal(double.IsFinite(x) && double.IsFinite(y) ? anchor.Center : anchor.Origin, fallback);
    }

    [Fact]
    public void RejectsNonFinitePoints()
    {
        var anchor = new Anchor(new Point(2, 3), new Vector(4, 0), new Vector(0, 6));
        var invalid = new Point(double.NegativeInfinity, 0);
        Assert.False(anchor.Contains(invalid));
        Assert.Equal(anchor.Center, anchor.EdgeToward(invalid));
        var invalidAnchor = new Anchor(invalid, anchor.Horizontal, anchor.Vertical);
        Assert.False(invalidAnchor.IsValid);
        Assert.Equal(default(Point), invalidAnchor.EdgeToward(anchor.Center));
    }
}
