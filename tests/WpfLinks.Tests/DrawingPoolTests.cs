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
    public Task ReusesOnlyVisibleDrawingsAcrossTwoHundredPages() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var rows = new List<BareEndpoint>();
        var links = new ObservableCollection<Link>();
        for (int i = 0; i < 80; i++)
        {
            var a = new BareEndpoint();
            var b = new BareEndpoint();
            Place(host, a, $"a{i}", 10, i * 2);
            Place(host, b, $"b{i}", 240, i * 2);
            rows.Add(a);
            rows.Add(b);
            links.Add(new($"a{i}", $"b{i}") { Thickness = 7, Color = Colors.Red });
        }
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Equal(80, overlay.DrawingCount);
        var original = Enumerable.Range(0, 80).Select(i => VisualTreeHelper.GetChild(overlay, i)).ToHashSet();
        links.Clear();
        Links.Synchronize(host);
        Assert.Equal(0, overlay.DrawingCount);
        Assert.Equal(64, overlay.SpareCount);
        Assert.Equal(2, VisualTreeHelper.GetChildrenCount(overlay));
        Assert.Null(Links.HitTest(host, new Point(140, 15)));

        for (int i = 0; i < 120; i++)
            links.Add(new($"source{i}", $"target{i}"));
        for (int page = 0; page < 200; page++)
        {
            int offset = page % 2 * 60;
            for (int i = 0; i < 60; i++)
            {
                Links.SetId(rows[i * 2], links[offset + i].Source);
                Links.SetId(rows[i * 2 + 1], links[offset + i].Target);
            }
            Links.Synchronize(host);
            Assert.Equal(60, overlay.DrawingCount);
            Assert.Equal(4, overlay.SpareCount);
            Assert.Equal(62, VisualTreeHelper.GetChildrenCount(overlay));
            Assert.Null(overlay.RouteAt(60 - offset));
            Assert.Same(links[offset], Links.HitTest(host, new Point(140, 15)));
            for (int i = 0; i < 60; i++)
                Assert.Contains(VisualTreeHelper.GetChild(overlay, i), original);
        }
        var first = (DrawingVisual)VisualTreeHelper.GetChild(overlay, 0);
        var drawing = Assert.IsType<GeometryDrawing>(Assert.Single(first.Drawing.Children));
        Assert.Equal(Links.GetThickness(host), drawing.Pen.Thickness);
        Assert.Same(Links.GetStroke(host), drawing.Pen.Brush);
    });

    [Fact]
    public Task ReassignmentKeepsTheDrawingButChangesItsHitRecord() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var a = new BareEndpoint();
        var b = new BareEndpoint();
        Place(host, a, "a", 10, 10);
        Place(host, b, "b", 240, 10);
        var links = new ObservableCollection<Link> { new("a", "b"), new("c", "d"), new("e", "f") };
        Links.SetHighContrast(host, false);
        Links.SetConnections(host, links);
        decorator.Child = host;
        var layer = GetAdorner(host);
        var first = Links.GetPath(host, links[0]);
        Assert.NotNull(first);
        var counters = layer.Metrics = new RefreshMetrics();
        Links.SetId(a, "c");
        Links.SetId(b, "d");
        Assert.Same(first, Links.GetPath(host, links[1]));
        Assert.Null(Links.GetPath(host, links[0]));
        Assert.Same(links[1], Links.HitTest(host, new Point(140, 25)));
        Assert.Equal(0, counters.RouteDraws);
        Assert.Equal(0, layer.SpareCount);
        Canvas.SetTop(b, 80);
        host.UpdateLayout();
        Links.SetId(a, "e");
        Links.SetId(b, "f");
        var moved = Links.GetPath(host, links[2]);
        Assert.NotSame(first, moved);
        Assert.Null(Links.HitTest(host, new Point(140, 25)));
        Assert.True(counters.RouteDraws > 0);
        Links.SetId(b, null);
        Links.Synchronize(host);
        Assert.Equal(1, layer.SpareCount);
        Links.SetId(b, "f");
        Assert.NotSame(moved, Links.GetPath(host, links[2]));
    });

    [Fact]
    public Task SharedStrokesDoNotFreezeOrRetainMutableSettings() => WithWindow(decorator =>
    {
        var host = new Canvas();
        Place(host, new BareEndpoint(), "a", 10, 10);
        Place(host, new BareEndpoint(), "b", 240, 10);
        Place(host, new BareEndpoint(), "c", 240, 100);
        var first = new Link("a", "b");
        var second = new Link("a", "c");
        Links.SetHighContrast(host, false);
        Links.SetConnections(host, [first, second]);
        decorator.Child = host;
        var layer = GetAdorner(host);
        Pen Read(int index)
        {
            Links.Synchronize(host);
            var view = (DrawingVisual)VisualTreeHelper.GetChild(layer, index);
            return Assert.IsType<GeometryDrawing>(Assert.Single(view.Drawing.Children)).Pen;
        }
        var original = Read(0);
        Assert.True(original.IsFrozen);
        Assert.Same(original, Read(1));
        Links.SetThickness(host, 7);
        Assert.NotSame(original, Read(0));
        Assert.Same(Read(0), Read(1));
        Assert.Equal(7, Read(1).Thickness);
        Links.SetStyleResolver(host, record => record == first ? new LinkAppearance { Dashed = true } : null);
        Assert.NotEmpty(Read(0).DashStyle.Dashes);
        Assert.Empty(Read(1).DashStyle.Dashes);
        var mutable = new SolidColorBrush(Colors.Teal);
        Links.SetStroke(host, mutable);
        Assert.Same(mutable, Read(1).Brush);
        Assert.False(mutable.IsFrozen);
        mutable.Color = Colors.Coral;
        Assert.Equal(Colors.Coral, ((SolidColorBrush)Read(0).Brush).Color);
        Links.SetStyleResolver(host, null);
        Links.SetStroke(host, Brushes.Olive);
        Assert.Same(Brushes.Olive, Read(1).Brush);
        Assert.Same(Read(0), Read(1));
    });

    [Fact]
    public Task DrawsOnePathForEachOfTwentyFiveGroupPairs() => WithWindow(decorator =>
    {
        var host = new Canvas();
        var links = new ObservableCollection<Link>();
        var parents = new ObservableCollection<LinkParent>();
        for (int i = 0; i < 5; i++)
        {
            var left = new BareEndpoint();
            var right = new BareEndpoint();
            Place(host, left, $"left{i}", 10, i * 40);
            Place(host, right, $"right{i}", 240, i * 40);
            Links.SetIsExpanded(left, false);
            Links.SetIsExpanded(right, false);
        }
        for (int i = 0; i < 200; i++)
        {
            parents.Add(new($"a{i}", $"left{i % 5}"));
            parents.Add(new($"b{i}", $"right{i / 5 % 5}"));
            links.Add(new($"a{i}", $"b{i}"));
        }
        Links.SetParents(host, parents);
        Links.SetBundleGroupLinks(host, true);
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        Assert.Equal(25, overlay.DrawingCount);
        Assert.Equal(27, VisualTreeHelper.GetChildrenCount(overlay));
        Assert.Equal(8, Links.GetBundleMembers(host, links[199]).Count);
        Links.SetBundleGroupLinks(host, false);
        Links.Synchronize(host);
        Assert.Equal(200, overlay.DrawingCount);
        Links.SetBundleGroupLinks(host, true);
        Links.Synchronize(host);
        Assert.Equal(25, overlay.DrawingCount);
        Assert.Equal(64, overlay.SpareCount);
    });
}
