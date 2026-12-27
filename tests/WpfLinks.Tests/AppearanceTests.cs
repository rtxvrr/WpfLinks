// SPDX-License-Identifier: MPL-2.0
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task InvalidatesOnlyOneStyledDrawingAndRestoresItAfterSelection() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new Border { Width = 40, Height = 40 }, "a", 10, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "b", 230, 20);
        Place(host, new Border { Width = 40, Height = 40 }, "c", 230, 140);
        var first = new Link("a", "b");
        var other = new Link("a", "c");
        Links.SetConnections(host, [first, other]);
        Links.SetHighContrast(host, false);
        var current = new LinkAppearance { Stroke = Brushes.DarkGoldenrod, Thickness = 3 };
        int resolutions = 0;
        Links.SetStyleResolver(host, link => { ++resolutions; return ReferenceEquals(link, first) ? current : null; });
        decorator.Child = host;
        var layer = GetAdorner(host);
        layer.Refresh();
        var untouched = Links.GetPath(host, other);
        var path = Links.GetPath(host, first);
        Pen Stroke(int index) => ((DrawingVisual)VisualTreeHelper.GetChild(layer, index)).Drawing.Children
            .OfType<GeometryDrawing>().Single().Pen;
        Assert.Same(Brushes.DarkGoldenrod, Stroke(0).Brush);
        Assert.Same(Links.GetStroke(host), Stroke(1).Brush);
        resolutions = 0;
        var counters = layer.Metrics = new RefreshMetrics();
        current = new LinkAppearance { Stroke = Brushes.Teal, Thickness = 4 };
        Links.InvalidateStyle(host, first);
        Links.InvalidateStyle(host, first);
        Links.Synchronize(host);
        Assert.Equal(1, resolutions);
        Assert.Equal(1, counters.RouteVisits);
        Assert.Equal(1, counters.RouteDraws);
        Assert.Equal(0, counters.IndexPasses + counters.ProjectionPasses);
        Assert.Same(Brushes.Teal, Stroke(0).Brush);
        Assert.Same(path, Links.GetPath(host, first));
        Assert.Same(untouched, Links.GetPath(host, other));
        Links.SetSelectedLink(host, first);
        Links.Synchronize(host);
        Assert.Same(Links.GetSelectionStroke(host), Stroke(1).Brush);
        Links.SetSelectedLink(host, null);
        Links.Synchronize(host);
        Assert.Same(Brushes.Teal, Stroke(0).Brush);
        Assert.Equal(1, resolutions);
        Links.SetStyleResolver(host, null);
        Links.Synchronize(host);
        Assert.Same(Links.GetStroke(host), Stroke(0).Brush);
    });
}
