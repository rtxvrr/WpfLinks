// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task UpdatesOnlyTheGuideWhileThePointerMoves() => WithWindow(decorator =>
    {
        var host = new CountingCanvas();
        var source = new BareEndpoint();
        Place(host, source, "a", 10, 30);
        var transform = new TranslateTransform();
        Place(host, new BareEndpoint { RenderTransform = transform }, "b", 225, 30);
        Place(host, new BareEndpoint(), "c", 225, 90);
        Place(host, new BareEndpoint(), "d", 225, 150);
        var links = new ObservableCollection<Link> { new("a", "b"), new("a", "c"), new("a", "d") };
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var work = new RefreshMetrics();
        overlay.Metrics = work;
        var before = overlay.RouteAt(0);
        int arranges = host.Arranges;
        for (int i = 0; i < 300; i++)
        {
            overlay.Preview(source, new Point(90 + i % 90, 20 + i % 180));
            overlay.Refresh();
        }
        Assert.Equal(4, Drawings(overlay).Length);
        overlay.Preview(null, default);
        overlay.Refresh();
        Assert.Equal(3, Drawings(overlay).Length);
        Assert.Equal(0, work.RouteVisits);
        Assert.Equal(arranges, host.Arranges);
        transform.X = 5;
        Links.Synchronize(host);
        Assert.NotEqual(before, overlay.RouteAt(0));
        Assert.Equal(1, work.RouteVisits);
        Links.SetSelectedLink(host, links[1]);
        Links.Synchronize(host);
        Assert.Equal(2, work.RouteVisits);
        Links.SetSelectedLink(host, links[2]);
        Links.Synchronize(host);
        Assert.Equal(4, work.RouteVisits);
        Assert.Equal(0, work.IndexPasses);
        Assert.Equal(0, work.ProjectionPasses);
    });

    [Fact]
    public Task UpdatesSharedTransformsAndPortsAcrossAThousandLinks() => WithWindow(decorator =>
    {
        var host = new CountingCanvas();
        var group = new Canvas { Width = 60, Height = 190 };
        var translate = new TranslateTransform();
        group.RenderTransform = new TransformGroup { Children = { translate } };
        host.Children.Add(group);
        var links = new ObservableCollection<Link>();
        var sharedShift = new TranslateTransform();
        var source = new BareEndpoint { RenderTransform = sharedShift };
        Links.SetPorts(source, [new Port { Id = "out" }]);
        Place(host, source, "a", 5, 65);
        for (int i = 0; i < 1000; i++)
        {
            var node = new BareEndpoint();
            Links.SetPorts(node, [new Port { Id = "in", Side = Dock.Left }]);
            Place(i < 2 ? group : host, node, $"node{i}", 200, i % 185);
            links.Add(new Link("a", $"node{i}") { SourcePort = "out", TargetPort = "in" });
        }
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var fixedRoute = overlay.RouteAt(500);
        Assert.NotNull(fixedRoute);
        var initial = overlay.RouteAt(0);
        Assert.NotNull(initial);
        var arranges = host.Arranges;
        for (int i = 0; i < 30; i++)
        {
            translate.X = i % 20;
            overlay.Refresh();
        }
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 300; i++)
        {
            translate.X = i % 20;
            overlay.Refresh();
        }
        timer.Stop();
        Assert.Equal(219, overlay.RouteAt(0)!.Value.End.X, 4);
        Assert.Equal(219, overlay.RouteAt(1)!.Value.End.X, 4);
        Assert.Equal(fixedRoute, overlay.RouteAt(500));
        Assert.NotEqual(initial, overlay.RouteAt(0));
        Assert.Equal(arranges, host.Arranges);
        output.WriteLine($"1000 links, two moving ports, 300 synchronous updates: {timer.Elapsed.TotalMilliseconds:F2} ms");

        translate.X = 150;
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        translate.X = 0;
        DrainDispatcher();
        Assert.Equal(initial, overlay.RouteAt(0));

        for (int i = 0; i < 5; i++)
        {
            sharedShift.X = i;
            overlay.Refresh();
        }
        timer.Restart();
        for (int i = 0; i < 30; i++)
        {
            sharedShift.X = i % 10;
            overlay.Refresh();
        }
        timer.Stop();
        Assert.Equal(54, overlay.RouteAt(0)!.Value.Start.X, 4);
        Assert.Equal(54, overlay.RouteAt(999)!.Value.Start.X, 4);
        Assert.Equal(arranges, host.Arranges);
        output.WriteLine($"1000 links, shared moving port, 30 synchronous updates: {timer.Elapsed.TotalMilliseconds:F2} ms");
    });
}
