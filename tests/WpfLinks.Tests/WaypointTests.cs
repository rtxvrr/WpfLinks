// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public class WaypointTests
{
    [Fact]
    public void RebasingPreservesPositionAndNearestIsChosenOnlyOnce()
    {
        var request = new RouteRequest(new(30, 50), new(1, 0), new(270, 50), new(-1, 0),
            new(0, 0, 300, 180), 12, 0, 1);
        var position = new Point(105, 80);
        foreach (var origin in Enum.GetValues<WaypointOrigin>())
            Assert.Equal(position, Waypoint.At(request, position, origin).Resolve(request));
        var point = Waypoint.Nearest(request, position);
        Assert.Equal(WaypointOrigin.Source, point.Origin);
        Assert.Equal(WaypointOrigin.Target, Waypoint.Nearest(request, new(205, 50)).Origin);
        var moved = request with { Start = new Point(60, 10), End = position };
        Assert.Equal(new Point(135, 40), point.Resolve(moved));
        Assert.Equal(position, Waypoint.At(request, position, WaypointOrigin.Host).Resolve(moved));
        Assert.Throws<ArgumentOutOfRangeException>(() => Waypoint.At(request, position, (WaypointOrigin)100));
    }
}
