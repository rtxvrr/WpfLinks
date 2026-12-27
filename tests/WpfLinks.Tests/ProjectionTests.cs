// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task BundlesOnlyGroupPairsAndKeepsIndividualSelection() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = System.Windows.Media.Brushes.Transparent };
        var left = new BareEndpoint();
        var right = new BareEndpoint();
        Place(host, left, "left", 10, 60);
        Place(host, right, "right", 230, 60);
        Place(host, new BareEndpoint(), "one", 10, 130);
        Place(host, new BareEndpoint(), "two", 10, 170);
        Place(host, new BareEndpoint(), "other", 230, 130);
        Links.SetIsExpanded(left, false);
        Links.SetIsExpanded(right, false);
        Links.SetParents(host, [new("one", "left"), new("two", "left"), new("other", "right")]);
        var links = new ObservableCollection<Link>
        {
            new("left", "right"), new("one", "other"), new("other", "two")
        };
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Equal(3, Lines(overlay).Length);
        Links.SetBundleGroupLinks(host, true);
        Assert.Single(Lines(overlay));
        Assert.Equal(links.ToArray(), Links.GetBundleMembers(host, links[1]));
        var point = overlay.RouteAt(0)!.Value.At(.5);
        Assert.Same(links[0], Links.HitTest(host, point));
        var second = links[1];
        Links.SetSelectedLink(host, second);
        Assert.Same(second, Links.HitTest(host, point));
        Assert.True(Links.DeleteSelected(host));
        Assert.DoesNotContain(second, links);
        Assert.Single(Lines(overlay));
        Links.SetIsExpanded(right, true);
        Assert.Equal(2, Lines(overlay).Length);
        Links.SetIsExpanded(right, false);
        Links.SetBundleGroupLinks(host, false);
        Assert.Equal(2, Lines(overlay).Length);
    });

    [Fact]
    public Task RestoresChildPortsAfterBothBranchesCollapse() => WithWindow(decorator =>
    {
        var host = new Canvas();
        Border Add(string id, int x, int y, Dock side)
        {
            var control = new Border { Width = 60, Height = 30 };
            Place(host, control, id, x, y);
            Links.SetPorts(control, [new Port { Id = id, Side = side }]);
            return control;
        }
        var root = Add("root", 10, 10, Dock.Right);
        var group = Add("group", 20, 50, Dock.Right);
        var first = Add("one", 30, 90, Dock.Right);
        var second = Add("two", 30, 130, Dock.Right);
        var other = Add("other", 245, 20, Dock.Left);
        var leaf = Add("leaf", 225, 160, Dock.Left);
        var original = new Link("one", "leaf") { SourcePort = "one", TargetPort = "leaf" };
        var links = new ObservableCollection<Link>
        {
            original,
            new("two", "leaf") { SourcePort = "two", TargetPort = "leaf" },
            new("one", "two") { SourcePort = "one", TargetPort = "two" }
        };
        var parents = new ObservableCollection<LinkParent>
        {
            new("one", "group", "group"), new("two", "group", "group"),
            new("group", "root", "root"), new("leaf", "other", "other")
        };
        Links.SetConnections(host, links);
        Links.SetParents(host, parents);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var initial = Assert.IsType<LinkRoute>(overlay.RouteAt(0));
        Assert.Equal(new Point(90, 105), initial.Start);
        Assert.Equal(new Point(225, 175), initial.End);

        Links.SetIsExpanded(group, false);
        first.Visibility = second.Visibility = Visibility.Collapsed;
        DrainDispatcher();
        Assert.Equal(new Point(80, 65), overlay.RouteAt(0)?.Start);
        Assert.Null(overlay.RouteAt(2));
        Links.SetIsExpanded(root, false);
        Links.SetIsExpanded(other, false);
        host.Children.Remove(group);
        host.Children.Remove(first);
        leaf.Visibility = Visibility.Collapsed;
        DrainDispatcher();
        Assert.Equal(new Point(70, 25), overlay.RouteAt(0)?.Start);
        Assert.Equal(new Point(245, 35), overlay.RouteAt(0)?.End);
        Assert.NotEqual(overlay.RouteAt(0)?.At(.5), overlay.RouteAt(1)?.At(.5));
        Assert.Same(original, links[0]);

        Links.SetIsExpanded(root, true);
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        host.Children.Add(group);
        host.Children.Add(first);
        Links.SetIsExpanded(group, true);
        Links.SetIsExpanded(other, true);
        first.Visibility = second.Visibility = leaf.Visibility = Visibility.Visible;
        DrainDispatcher();
        Assert.Equal(initial, overlay.RouteAt(0));
        Assert.NotNull(overlay.RouteAt(2));
        Assert.Same(original, links[0]);

        parents.Add(new LinkParent("one", "other"));
        DrainDispatcher();
        Assert.Null(overlay.RouteAt(0));
        Links.SetParents(host, null);
        DrainDispatcher();
        Assert.Equal(initial, overlay.RouteAt(0));
    });

    [Fact]
    public Task UsesTheNativeExpansionStateOfATreeItem() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var group = new TreeViewItem { Header = "Folder", Width = 80, Height = 40 };
        Place(host, group, "folder", 10, 20);
        Place(host, new BareEndpoint(), "item", 20, 140);
        Place(host, new BareEndpoint(), "end", 240, 40);
        Links.SetParents(host, [new LinkParent("item", "folder")]);
        Links.SetConnections(host, [new Link("item", "end")]);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.True(overlay.RouteAt(0)?.Start.Y < 65);
        group.IsExpanded = true;
        DrainDispatcher();
        Assert.True(overlay.RouteAt(0)?.Start.Y >= 140);
        group.Style = new Style(typeof(TreeViewItem)) { Setters = { new Setter(Links.IsExpandedProperty, false) } };
        DrainDispatcher();
        Assert.True(overlay.RouteAt(0)?.Start.Y < 65);
    });
}
