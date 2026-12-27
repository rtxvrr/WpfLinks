// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfLinks.Experimental;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task CustomPathsSharePickingAndRefreshOnlyWhenInputsChange() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        Place(host, new Border { Width = 25, Height = 40 }, "a", 10, 30);
        Place(host, new Border { Width = 25, Height = 40 }, "b", 205, 110);
        var item = new Link("a", "b");
        Links.SetConnections(host, [item]);
        decorator.Child = host;
        var view = GetAdorner(host);
        int count = 0;
        foreach (bool top in new[] { false, true })
        {
            foreach (double scale in new[] { 1, 1.25 })
            {
                host.LayoutTransform = new ScaleTransform(scale, scale);
                host.UpdateLayout();
                Point corner = default;
                Routing.SetBuilder(host, (record, r) =>
                {
                    ++count;
                    corner = top ? new(100, r.Clearance) : new(100, r.End.Y);
                    return [r.Start, corner, corner, r.End];
                });
                var request = Routing.GetRequest(host, item)!.Value;
                Assert.Equal(VisualTreeHelper.GetDpi(host).PixelsPerDip, request.PixelsPerDip);
                Assert.Equal(new Rect(host.RenderSize), request.Bounds);
                Assert.Equal(1, request.StartOutward.Length, 5);
                Assert.Equal(1, request.EndOutward.Length, 5);
                Assert.Equal(RouteResult.Custom, Routing.GetResult(host, item));
                var geometry = Links.GetPath(host, item)!;
                Assert.True(geometry.IsFrozen);
                var midpoint = corner + (request.End - corner) * .5;
                Assert.True(geometry.StrokeContains(new Pen(Brushes.Black, 1), midpoint));
                Assert.Same(item, Links.HitTest(host, midpoint));
                int before = count;
                view.LayoutChanged();
                view.Refresh();
                Assert.Same(geometry, Links.GetPath(host, item));
                Assert.Equal(before, count);
                Routing.Invalidate(host, item);
                view.Refresh();
                Assert.Equal(before + 1, count);
                Assert.True(Links.BeginKeyboardEdit(host, new("a")));
                Links.PreviewKeyboardTarget(host, new("b"));
                Links.CancelEdit(host);
                view.Refresh();
                Assert.Null(view.PreviewRoute);
                Assert.Same(item, Links.HitTest(host, midpoint));
            }
        }
        Routing.SetBuilder(host, (_, _) => throw new InvalidOperationException());
        Assert.Equal(RouteResult.Rejected, Routing.GetResult(host, item));
        Assert.NotNull(Links.GetPath(host, item));
        Routing.SetBuilder(host, null);
        Assert.Equal(RouteResult.Automatic, Routing.GetResult(host, item));
        Assert.Null(Routing.GetRequest(host, item));
        Links.GetConnections(host)!.Clear();
        Assert.Equal(RouteResult.Hidden, Routing.GetResult(host, item));
    });

    [Fact]
    public void RejectsDegenerateOrUnboundedBuildersBeforeDrawing()
    {
        var item = new Link("a", "b");
        var request = new RouteRequest(new(0, 0), new(1, 0), new(50, 80), new(-1, 0), new(0, 0, 100, 100), 5, 0, 1);
        Assert.Null(CustomPath.Build((_, _) => [], item, request with { End = request.Start }, out var coincident));
        Assert.Equal(RouteResult.Rejected, coincident);
        foreach (RouteBuilder invalid in new RouteBuilder[] {
            (_, _) => [new Point(double.NaN, 0)],
            (_, _) => [new Point(0, double.PositiveInfinity)],
            (_, _) => [new Point(-1, 90)],
            (_, _) => Enumerable.Repeat(new Point(5, 6), int.MaxValue),
            (_, _) => throw new InvalidOperationException()
        })
        {
            Assert.Null(CustomPath.Build(invalid, item, request, out var result));
            Assert.Equal(RouteResult.Rejected, result);
        }
        foreach (double dpi in new[] { 1, 1.25, 1.5, 2 })
        {
            var path = CustomPath.Build((_, r) => [r.Start, new Point(10 / r.PixelsPerDip, 0), r.End],
                item, request with { PixelsPerDip = dpi }, out var result)!;
            Assert.Equal(RouteResult.Custom, result);
            Assert.Equal(2, path.Segments);
            Assert.Equal(new Point(10 / dpi, 0), path.At(.5));
            Assert.Equal(request.End, path.At(1));
        }
    }
}
