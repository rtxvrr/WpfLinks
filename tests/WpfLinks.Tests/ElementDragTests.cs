// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task UsesTheNearestPortOnlyForOptedInElementBodies() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.Transparent };
        var button = new Button { Width = 100, Height = 80 };
        Place(host, button, "source", 20, 20);
        Links.SetPorts(button, [
            new Port { Id = "top", Offset = 0.25 },
            new Port { Id = "bottom", Offset = 0.75, Radius = 30 }
        ]);
        var plain = new BareEndpoint();
        Place(host, plain, "plain", 200, 20);
        Links.SetConnections(host, []);
        decorator.Child = host;
        DrainDispatcher();
        var session = Links.Session(host)!;
        var body = new Point(50, 45);
        Assert.False(Links.GetAllowElementDrag(host));
        Assert.Null(session.Pick(body));
        Assert.Equal("top", session.Pick(new Point(123, 40))?.PortId);

        Links.SetAllowElementDrag(host, true);
        Assert.Equal("top", session.Pick(body, out var fromBody)?.PortId);
        Assert.True(fromBody);
        Assert.Equal("bottom", session.Pick(new Point(50, 85))?.PortId);
        Assert.Equal("bottom", session.Pick(new Point(118, 80), out fromBody)?.PortId);
        Assert.False(fromBody);
        // The larger lower marker contains this point even though the upper center is closer.
        Assert.Equal("bottom", session.Pick(new Point(118, 57), out fromBody)?.PortId);
        Assert.False(fromBody);
        Assert.Null(session.Pick(new Point(155, 80)));
        Assert.Equal(new PortHit(plain, null), session.Pick(new Point(210, 30), out fromBody));
        Assert.False(fromBody);
        Links.SetAllowElementDrag(host, false);
        Assert.Null(session.Pick(body));
    });

    [Fact]
    public Task IgnoresHiddenAndAmbiguousPortsAndCoveredBodies() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.Transparent };
        var element = new Border { Width = 100, Height = 80, Background = Brushes.White };
        Place(host, element, "node", 20, 20);
        var ports = new PortCollection
        {
            new() { Id = "duplicate", Offset = 0.2 },
            new() { Id = "duplicate", Offset = 0.4 },
            new() { Id = "visible", Offset = 0.8 }
        };
        Links.SetPorts(element, ports);
        Links.SetConnections(host, []);
        Links.SetAllowElementDrag(host, true);
        decorator.Child = host;
        DrainDispatcher();
        var session = Links.Session(host)!;
        var body = new Point(60, 36);
        Assert.Equal("visible", session.Pick(body)?.PortId);
        ports[2].Id = " ";
        Assert.Null(session.Pick(body));
        ports[2].Id = "visible";
        Canvas.SetLeft(element, host.ActualWidth - 60);
        DrainDispatcher();
        Assert.Null(session.Pick(new Point(host.ActualWidth - 30, 36)));
        Canvas.SetLeft(element, 20);
        var cover = new Button { Width = 100, Height = 80 };
        Canvas.SetLeft(cover, 20);
        Canvas.SetTop(cover, 20);
        host.Children.Add(cover);
        DrainDispatcher();
        Assert.Null(session.Pick(body));
        host.Children.Remove(cover);
        element.IsEnabled = false;
        DrainDispatcher();
        Assert.Null(session.Pick(body));
    });

    [Fact]
    public Task WaitsForMovementBeyondEitherSystemDragThreshold() => WithWindow(_ =>
    {
        var start = new Point(20, 20);
        var x = SystemParameters.MinimumHorizontalDragDistance;
        var y = SystemParameters.MinimumVerticalDragDistance;
        Assert.False(LinkSession.ExceedsDragThreshold(start, start));
        Assert.False(LinkSession.ExceedsDragThreshold(start, start + new Vector(x, y)));
        Assert.True(LinkSession.ExceedsDragThreshold(start, start + new Vector(-x - 1, 0)));
        Assert.True(LinkSession.ExceedsDragThreshold(start, start + new Vector(0, y + 1)));
    });
}
