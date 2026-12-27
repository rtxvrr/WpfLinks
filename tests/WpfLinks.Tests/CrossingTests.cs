// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task CrossingsOnlyClipVisibleDrawingsAndDetachDuringEdits() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        void Add(string id, double x, double y) => Place(host, new Border { Width = 20, Height = 20 }, id, x, y);
        Add("a", 10, 10);
        Add("b", 290, 210);
        Add("c", 10, 210);
        Add("d", 290, 10);
        var selected = new Link("a", "b");
        var other = new Link("c", "d");
        Links.SetShape(host, LinkShape.Straight);
        Links.SetShowOffscreenLinks(host, false);
        Links.SetConnections(host, [selected, other, ..Enumerable.Range(0, 1000).Select(i => new Link("a", $"absent{i}"))]);
        Links.SetSelectedLink(host, selected);
        Crossings.SetIsEnabled(host, true);
        decorator.Child = host;
        var layer = GetAdorner(host);
        var original = Links.GetPath(host, other);
        var frame = new DispatcherFrame();
        int remaining = 120;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
        timer.Tick += (_, _) => { if (--remaining == 0 || Crossings.GetCount(host) != 0) frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
        Assert.Equal(1, Crossings.GetCount(host));
        Assert.Equal(1, layer.BridgeCandidates);
        var lower = (DrawingVisual)VisualTreeHelper.GetChild(layer, 0);
        Assert.NotNull(lower.Clip);
        Assert.False(lower.Clip.FillContains(new Point(160, 120)));
        Assert.Same(original, Links.GetPath(host, other));
        Assert.Same(other, Links.HitTest(host, new(154, 124)));
        Assert.True(Links.BeginKeyboardEdit(host, new("c")));
        layer.Refresh();
        Assert.Equal(0, Crossings.GetCount(host));
        Assert.Null(lower.Clip);
        Links.CancelEdit(host);
        layer.Refresh();
        Links.SetConnections(host, null);
        Assert.Equal(0, Crossings.GetCount(host));
        Assert.Null(lower.Clip);
    });

    [Fact]
    public void ParallelPathsAndDisjointSegmentsDoNotCross()
    {
        Assert.Null(LinkAdorner.Intersect(new(0, 0), new(10, 0), new(0, 0), new(8, 0)));
        Assert.Null(LinkAdorner.Intersect(new(0, 0), new(10, 0), new(13, 3), new(13, -3)));
        Assert.Equal(new Point(5, 0), LinkAdorner.Intersect(new(0, 0), new(10, 0), new(5, 3), new(5, -3)));
    }
}
