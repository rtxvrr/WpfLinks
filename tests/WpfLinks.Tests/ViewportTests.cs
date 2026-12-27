// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task CanPinOnlyOneEndToItsOwnScrollBoundary() => WithWindow(decorator =>
    {
        var content = new Canvas { Height = 500 };
        var first = new BareEndpoint();
        var last = new BareEndpoint();
        Place(content, first, "first", 20, 20);
        Place(content, last, "last", 160, 320);
        Links.SetPorts(last, [new Port { Id = "in", Side = Dock.Left }]);
        var viewer = new ScrollViewer
        {
            Content = content, Height = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
        };
        var host = new Grid { Children = { viewer } };
        Links.SetConnections(host, [new Link("first", "last") { TargetPort = "in" }]);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Null(overlay.RouteAt(0));
        Links.SetShowOffscreenLinks(host, true);
        DrainDispatcher();
        var bottom = Assert.IsType<LinkRoute>(overlay.RouteAt(0));
        var topEdge = content.TranslatePoint(default, host).Y;
        Assert.Equal(topEdge + viewer.ViewportHeight, bottom.End.Y, 3);
        Assert.Equal(160, bottom.End.X, 3);
        Links.GetPorts(last)![0].Id = "other";
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        Links.GetPorts(last)![0].Id = "in";
        viewer.ScrollToVerticalOffset(100);
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        viewer.ScrollToVerticalOffset(240);
        DrainDispatcher();
        var top = Assert.IsType<LinkRoute>(overlay.RouteAt(0));
        Assert.Equal(topEdge, top.Start.Y, 3);
        first.Visibility = Visibility.Collapsed;
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        first.Visibility = Visibility.Visible;
        Links.SetShowOffscreenLinks(host, false);
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
    });

    [Fact]
    public Task RestoresVirtualRowsWithoutChangingTheConnection() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var model = new Link("source", "child") { TargetPort = "in" };
        var layout = new RecycledRows();
        Place(host, new BareEndpoint(), "source", 10, 30);
        Links.SetConnections(host, [model, new("child", "unknown")]);
        Links.SetParents(host, [new("child", "group", "summary")]);
        Links.SetVirtualLayout(host, layout);
        Links.SetShowOffscreenLinks(host, true);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Equal(new Point(230, 190), overlay.RouteAt(0)?.End);
        Assert.Null(overlay.RouteAt(1));
        layout.Collapsed = true;
        Links.Refresh(host);
        DrainDispatcher();
        Assert.Equal(new Point(210, 190), overlay.RouteAt(0)?.End);
        layout.Collapsed = false;
        var child = new BareEndpoint();
        Links.SetPorts(child, [new Port { Id = "in", Side = Dock.Left }]);
        Place(host, child, "child", 240, 120);
        DrainDispatcher();
        Assert.Equal(new Point(240, 135), overlay.RouteAt(0)?.End);
        Links.SetId(child, "different");
        DrainDispatcher();
        Assert.Equal(new Point(230, 190), overlay.RouteAt(0)?.End);
        Assert.Same(model, Links.GetConnections(host)![0]);
        Links.SetVirtualLayout(host, null);
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
    });

    private sealed class RecycledRows : IVirtualLinkLayout
    {
        public bool Collapsed { get; set; }
        public bool IsCollapsed(string groupId) => groupId == "group" && Collapsed;
        public OffscreenEndpoint? Locate(string id, string? port) => (id, port) switch
        {
            ("child", "in") => new(new Point(230, 190), Dock.Left),
            ("group", "summary") => new(new Point(210, 190), Dock.Left),
            _ => null
        };
    }
}
