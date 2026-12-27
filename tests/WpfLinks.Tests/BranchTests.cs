// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task TrunkEmphasisFollowsItsVisibleBranchesAndPreview() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var source = new Border { Width = 25, Height = 40 };
        Links.SetPorts(source, [new Port { Id = "out" }]);
        Place(host, source, "a", 10, 100);
        Place(host, new Border { Width = 20, Height = 20 }, "top", 260, 20);
        var lower = new Border { Width = 20, Height = 20 };
        Place(host, lower, "bottom", 260, 180);
        var first = new Link("a", "top").WithPorts("out", null);
        var second = new Link("a", "bottom").WithPorts("out", null);
        Branches.SetLength(host, 80);
        Links.SetConnections(host, [first, second]);
        decorator.Child = host;
        _ = GetAdorner(host);

        double[] Opacities() => LinkScene.Capture(host).Paths.Select(path => path.Opacity).ToArray();
        Links.SetFocusFilter(host, _ => false);
        Assert.Equal(new[] { .15, .15, .15 }, Opacities());
        Links.SetPreviewLink(host, second);
        Assert.Equal(new[] { .15, 1, 1 }, Opacities());
        Links.SetPreviewLink(host, null);
        Assert.Equal(new[] { .15, .15, .15 }, Opacities());
        Links.SetFocusFilter(host, link => ReferenceEquals(link, second));
        Assert.Equal(new[] { .15, 1, 1 }, Opacities());
        lower.Visibility = Visibility.Collapsed;
        Assert.Equal(new[] { .15, .15 }, Opacities());
        Links.SetFocusFilter(host, null);
        Assert.Equal(new[] { 1d, 1d }, Opacities());
    });

    [Fact]
    public Task TrunkClickOffersEveryBranchAndOnlyOneCountLabel() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var source = new Border { Width = 25, Height = 40 };
        Links.SetPorts(source, [new Port { Id = "out" }]);
        Place(host, source, "a", 10, 100);
        var links = new ObservableCollection<Link>();
        for (int i = 0; i < 100; ++i)
        {
            string target = $"item{i}";
            Place(host, new Border { Width = 20, Height = 2 }, target, 270, 20 + i * 2);
            links.Add(new Link("a", target).WithPorts("out", null));
        }
        Branches.SetLength(host, 80);
        Links.SetConnections(host, links);
        var picker = new TestInspectionCommand();
        Links.SetInspectCommand(host, picker);
        decorator.Child = host;
        var layer = GetAdorner(host);
        var stem = Branches.GetTrunk(host, links[0])!;
        Assert.True(stem.IsFrozen);
        Assert.Equal("100", Branches.GetCountLabel(host, links[0])?.Text);
        var center = new Point(75, 120);
        Assert.True(Links.Session(host)!.SelectAt(center));
        var entries = Assert.IsType<ReadOnlyCollection<LinkCandidate>>(picker.Selection);
        Assert.Equal(100, entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            Assert.Same(links[i], entries[i].Link);
            Links.SetSelectedLink(host, links[i]);
            Assert.Same(stem, Branches.GetTrunk(host, links[i]));
            Assert.Same(links[i], Links.HitTest(host, center));
            Assert.Equal(new Point(stem.Bounds.Right, 120), layer.RouteAt(i)!.Value.Start);
        }
        host.Children[1].Visibility = Visibility.Collapsed;
        Links.Synchronize(host);
        Assert.Equal("99", Branches.GetCountLabel(host, links[1])?.Text);
        Assert.Null(Branches.GetTrunk(host, links[0]));
        Assert.Equal(99, Links.InspectAt(host, center).Count);
        Assert.Equal(100, links.Count);
        Branches.SetLength(host, 0);
        Assert.Null(Branches.GetTrunk(host, links[1]));
        Assert.Equal(new Point(35, 120), layer.RouteAt(1)!.Value.Start);
        Branches.SetLength(host, 80);
        Assert.NotNull(Branches.GetTrunk(host, links[1]));
        links.Clear();
        Assert.Empty(Links.InspectAt(host, center));
        Assert.Equal(0, layer.DrawingCount);
    });
}
