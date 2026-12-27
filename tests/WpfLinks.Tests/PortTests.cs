// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task CanPickALateBareEndpointBeforeTheNextRender() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Links.SetConnections(host, []);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var node = new BareEndpoint();
        var transform = new TranslateTransform();
        node.RenderTransform = transform;
        var port = new Port { Id = "out" };
        Links.SetPorts(node, [port]);
        Place(host, node, "new", 20, 20);
        DrainDispatcher();
        var session = Links.Session(host)!;
        Assert.Equal("out", session.Pick(new Point(63, 35))?.PortId);
        transform.X = 50;
        Assert.Null(session.Pick(new Point(63, 35)));
        Assert.Equal("out", session.Pick(new Point(112, 35))?.PortId);
        port.Id = "new-port";
        Assert.Equal("new-port", session.Pick(new Point(112, 35))?.PortId);
        Links.SetId(node, null);
        Assert.Null(overlay.PickPort(new Point(112, 35), null));
    });

    [Fact]
    public Task RecognizesTheOuterHalfOfAPortInsideAnItemsControl() => WithWindow(decorator =>
    {
        var row = new Border { Width = 70, Height = 40, Background = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(10, 10, 30, 0) };
        Links.SetId(row, "row");
        Links.SetPorts(row, [new Port { Id = "out", Radius = 7 }]);
        var items = new ItemsControl { Background = Brushes.Transparent, Items = { row } };
        var host = new Grid { Children = { items } };
        Links.SetConnections(host, []);
        decorator.Child = host;
        DrainDispatcher();
        var session = Links.Session(host)!;
        Assert.Same(row, session.Pick(row.TranslatePoint(new Point(75, 20), host))?.Owner);
        Assert.Same(row, session.Pick(row.TranslatePoint(new Point(65, 20), host))?.Owner);
        Assert.Null(session.Pick(row.TranslatePoint(new Point(45, 20), host)));
    });

    [Fact]
    public Task PicksOnlyNamedPortsAndTracksLiveChanges() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var start = new Border { Width = 60, Height = 80, Background = Brushes.AliceBlue };
        var finish = new Border { Width = 40, Height = 40, Background = Brushes.AliceBlue };
        Place(host, start, "node", 20, 20);
        Place(host, finish, "other", 210, 80);
        PortCollection ports = [new Port { Id = "top", Offset = 0.25 }, new Port { Id = "bottom", Offset = 0.75 }];
        Links.SetPorts(start, ports);
        Links.SetPorts(finish, [new Port { Id = "in", Side = Dock.Left }]);
        var links = new ObservableCollection<Link>();
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        Assert.Null(session.Pick(new Point(45, 54)));
        Assert.Equal("top", session.Pick(new Point(83, 40))?.PortId);
        Assert.Equal("bottom", session.Pick(new Point(78, 80))?.PortId);
        Assert.Equal("in", session.Pick(new Point(210, 100))?.PortId);

        Assert.True(Links.Create(host, new Link("node", "other").WithPorts("top", "in")).IsAllowed);
        Assert.True(Links.Create(host, new Link("node", "other").WithPorts("bottom", "in")).IsAllowed);
        Assert.False(Links.Create(host, new Link("other", "node").WithPorts("in", "top")).IsAllowed);
        Assert.Equal(2, links.Count);
        DrainDispatcher();
        Assert.Equal(new Point(80, 40), overlay.RouteAt(0)?.Start);
        Assert.Equal(new Point(210, 100), overlay.RouteAt(0)?.End);
        Assert.Equal(new Point(80, 80), overlay.RouteAt(1)?.Start);

        ports[0].Offset = 0.5;
        DrainDispatcher();
        Assert.Equal(new Point(80, 60), overlay.RouteAt(0)?.Start);
        ports.Add(new Port { Id = "top" });
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        Assert.Null(session.Pick(new Point(80, 60)));
        ports.RemoveAt(2);
        start.RenderTransform = new TranslateTransform(15, 0);
        DrainDispatcher();
        Assert.Equal(new Point(95, 60), overlay.RouteAt(0)?.Start);
        ports.RemoveAt(0);
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        Assert.NotNull(overlay.RouteAt(1));
    });

    [Fact]
    public Task KeepsNamedPreviewsOutsideTheSavedRouteSlots() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var start = new BareEndpoint();
        Place(host, start, "a", 10, 10);
        Place(host, new BareEndpoint(), "b", 200, 70);
        Links.SetPorts(start, [new Port { Id = "out" }]);
        var links = new ObservableCollection<Link>();
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var pointer = new Point(100, 100);
        overlay.Preview(start, pointer, "out");
        overlay.Refresh();
        Assert.Equal(new Point(50, 25), overlay.PreviewRoute?.Start);
        Assert.Equal(pointer, overlay.PreviewRoute?.End);
        Assert.Null(overlay.RouteAt(0));
        Assert.Equal(0, overlay.DrawingCount);
        links.Add(new("a", "b") { SourcePort = "out" });
        Links.Synchronize(host);
        Assert.NotNull(overlay.RouteAt(0));
        Assert.Equal(pointer, overlay.PreviewRoute?.End);
        overlay.Preview(null, default);
        overlay.Refresh();
        Assert.Null(overlay.PreviewRoute);
        Assert.NotNull(overlay.RouteAt(0));
        Assert.Equal(1, overlay.DrawingCount);
    });

    [Fact]
    public Task CapturesNamedPortAndFiltersTheProposedLink() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var start = new BareEndpoint();
        var target = new BareEndpoint();
        Place(host, start, "a", 10, 10);
        Place(host, target, "b", 200, 70);
        Links.SetPorts(start, [new Port { Id = "out" }]);
        Links.SetPorts(target, [new Port { Id = "in", Side = Dock.Left }]);
        var links = new ObservableCollection<Link>();
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        Link? rejected = null;
        Links.SetConnectionFilter(host, proposed => { rejected = proposed; return false; });
        Assert.True(session.Begin(start, new Point(100, 100), "out"));
        overlay.Refresh();
        Assert.Equal(new Point(50, 25), overlay.PreviewRoute?.Start);
        Assert.Equal(new Point(100, 100), overlay.PreviewRoute?.End);
        Assert.Empty(links);
        session.Complete(target, "in");
        Assert.Equal(new Link("a", "b") { SourcePort = "out", TargetPort = "in" }, rejected);
        Assert.Empty(links);
        Links.SetConnectionFilter(host, null);
        Assert.True(session.Begin(start, new Point(100, 100), "out"));
        session.Complete(target, "in");
        Assert.Equal(rejected, Assert.Single(links));
        Assert.False(host.IsMouseCaptured);
    });
}
