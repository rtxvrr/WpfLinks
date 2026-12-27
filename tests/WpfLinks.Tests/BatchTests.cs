// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task BatchesParentChangesUntilAFrameOrRead() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var group = new BareEndpoint();
        Place(host, group, "group", 10, 40);
        Links.SetIsExpanded(group, false);
        Place(host, new BareEndpoint(), "target", 240, 40);
        var link = new Link("child4999", "target");
        var parents = new ObservableCollection<LinkParent>();
        Links.SetParents(host, parents);
        Links.SetConnections(host, [link]);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var metrics = new RefreshMetrics();
        overlay.Metrics = metrics;
        for (int i = 0; i < 5000; i++)
            parents.Add(new($"child{i}", "group"));
        Assert.Equal(0, metrics.ParentPasses);
        DrainDispatcher();
        Assert.Equal(1, metrics.ParentPasses);
        Assert.NotNull(overlay.RouteAt(0));

        var mid = new Point(140, 55);
        parents.RemoveAt(4999);
        Assert.Null(Links.HitTest(host, mid));
        Assert.Equal(2, metrics.ParentPasses);
        parents.Clear();
        parents.Add(new("child4999", "missing"));
        parents[0] = new("child4999", "group");
        Assert.Same(link, Links.HitTest(host, mid));
        Assert.Equal(3, metrics.ParentPasses);

        parents.Clear();
        Links.SetParents(host, [new("child4999", "group")]);
        Links.SetParents(host, null);
        Links.Synchronize(host);
        Links.Synchronize(host);
        Assert.Null(overlay.RouteAt(0));
        Assert.Equal(4, metrics.ParentPasses);
        parents.Add(new("child4999", "group"));
        DrainDispatcher();
        Assert.Equal(4, metrics.ParentPasses);
    });
}
