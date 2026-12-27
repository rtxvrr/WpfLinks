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
    public Task MeasuresBandIndexMaintenanceForOneThousandVisibleRoutes() => WithWindow(_ =>
    {
        const int count = 1000, height = 1080, step = 32, repeats = 200;
        var random = new Random(32017);
        var bounds = new Rect[count];
        var bands = Enumerable.Range(0, height / step + 1).Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < count; i++)
        {
            var start = new Attachment(new Point(120, random.Next(height)), new Vector(1, 0));
            var end = new Attachment(new Point(1800, random.Next(height)), new Vector(-1, 0));
            var path = LinkRoute.Create(start, end, LinkShape.Bezier, .42).Geometry();
            bounds[i] = Rect.Inflate(path.Bounds, 6, 6);
        }
        void Rebuild()
        {
            foreach (var band in bands)
                band.Clear();
            for (int i = 0; i < bounds.Length; i++)
            {
                int first = Math.Max(0, (int)bounds[i].Top / step);
                int last = Math.Min(bands.Length - 1, (int)bounds[i].Bottom / step);
                for (int b = first; b <= last; b++)
                    bands[b].Add(i);
            }
        }

        var points = Enumerable.Range(0, 10000)
            .Select(_ => new Point(random.Next(1920), random.Next(height))).ToArray();
        Rebuild();
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < repeats; i++)
            Rebuild();
        double buildUs = timer.Elapsed.TotalMicroseconds / repeats;
        var linear = new int[points.Length];
        var indexed = new int[points.Length];
        timer.Restart();
        for (int p = 0; p < points.Length; p++)
            foreach (var rect in bounds)
                if (rect.Contains(points[p]))
                    linear[p]++;
        double scanUs = timer.Elapsed.TotalMicroseconds / points.Length;
        timer.Restart();
        for (int p = 0; p < points.Length; p++)
            foreach (int i in bands[(int)points[p].Y / step])
                if (bounds[i].Contains(points[p]))
                    indexed[p]++;
        double indexedUs = timer.Elapsed.TotalMicroseconds / points.Length;
        Assert.Equal(linear, indexed);
        output.WriteLine($"broad phase 1000 paths, scan {scanUs:F2} us, bands {indexedUs:F2} us, rebuild {buildUs:F2} us");
    });

    [Fact]
    public Task PickingMatchesExhaustiveSearchAtTenThousandPoints() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.Transparent };
        var links = new ObservableCollection<Link>();
        var shift = new TranslateTransform();
        var shapes = Enum.GetValues<LinkShape>();
        for (int row = 0; row < 6; row++)
        {
            Place(host, new BareEndpoint(), $"left{row}", 6, 5 + row * 38);
            Place(host, new BareEndpoint { RenderTransform = row == 1 ? shift : Transform.Identity },
                $"right{row}", 264, 5 + row * 38);
            for (int target = 0; target < 6; target++)
            {
                if (target == row)
                    continue;
                links.Add(new Link($"left{row}", $"right{target}")
                {
                    Shape = shapes[links.Count % shapes.Length],
                    Thickness = 1 + links.Count % 6
                });
            }
        }

        // Two straight strokes cross at exactly the same distance from the pointer.
        Place(host, new BareEndpoint(), "a", 10, 20);
        Place(host, new BareEndpoint(), "b", 250, 180);
        Place(host, new BareEndpoint(), "c", 10, 180);
        Place(host, new BareEndpoint(), "d", 250, 20);
        var first = new Link("a", "b") { Shape = LinkShape.Straight };
        var second = new Link("c", "d") { Shape = LinkShape.Straight };
        links.Add(first);
        links.Add(second);
        Links.SetConnections(host, links);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var session = Assert.IsType<LinkSession>(Links.Session(host));
        var random = new Random(32017);
        var points = new Point[10000];
        for (int i = 0; i < points.Length; i++)
            points[i] = new Point(random.NextDouble() * host.ActualWidth,
                random.NextDouble() * host.ActualHeight);

        Assert.Equal(links.Count, overlay.DrawingCount);
        var crossing = overlay.RouteAt(links.Count - 1)!.Value.At(0.5);
        Assert.Same(second, overlay.HitLink(crossing));
        Compare("initial", 0);

        Assert.True(session.SelectAt(crossing));
        Assert.Same(second, Links.GetSelectedLink(host));
        Compare("selected", 1);

        var previous = overlay.RouteAt(0)!.Value;
        shift.Y = 24;
        var oldPoint = previous.At(0.5);
        Assert.Same(overlay.HitLink(oldPoint), overlay.HitLink(oldPoint, useBounds: false));
        Assert.NotEqual(previous, overlay.RouteAt(0)!.Value);
        Links.SetSelectedLink(host, first);
        Assert.Same(first, overlay.HitLink(crossing));
        Assert.True(session.SelectAt(crossing));
        Assert.Same(first, Links.GetSelectedLink(host));
        Compare("moved", 2);

        Assert.True(Links.DeleteSelected(host));
        Assert.Null(Links.GetSelectedLink(host));
        Assert.Same(second, overlay.HitLink(crossing));
        Assert.Equal(links.Count, overlay.DrawingCount);
        Compare("deleted", 3);

        void Compare(string stage, int batch)
        {
            const int count = 2500;
            int offset = batch * count;
            for (int i = 0; i < 128; i++)
            {
                var point = points[offset + i];
                overlay.HitLink(point);
                overlay.HitLink(point, useBounds: false);
            }

            var actual = new Link?[count];
            var expected = new Link?[count];
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < count; i++)
                actual[i] = overlay.HitLink(points[offset + i]);
            var picking = timer.Elapsed;
            timer.Restart();
            for (int i = 0; i < count; i++)
                expected[i] = overlay.HitLink(points[offset + i], useBounds: false);
            timer.Stop();
            var exhaustive = timer.Elapsed;

            var metrics = new RefreshMetrics();
            overlay.Metrics = metrics;
            for (int i = 0; i < count; i++)
            {
                var point = points[offset + i];
                Assert.True(ReferenceEquals(expected[i], actual[i]),
                    $"{stage}, point {offset + i} at {point}: expected {expected[i]}, got {actual[i]}");
                Assert.Same(expected[i], overlay.HitLink(point));
            }
            overlay.Metrics = null;
            Assert.True(metrics.PickVisits > 0);
            Assert.InRange(metrics.StrokeTests, 1, metrics.PickVisits);
            double rejected = 1.0 - (double)metrics.StrokeTests / metrics.PickVisits;
            output.WriteLine($"{stage}, {count} points, {overlay.DrawingCount} routes, " +
                $"HitLink {picking.TotalMilliseconds:F2} ms, exhaustive {exhaustive.TotalMilliseconds:F2} ms, " +
                $"{metrics.PickVisits} visits, {metrics.StrokeTests} stroke tests, bounds rejected {rejected:P1}");
        }
    });
}
