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
