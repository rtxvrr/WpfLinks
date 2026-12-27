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
    [Theory]
    [InlineData(10_000)]
    [InlineData(100_000)]
    public Task ProfilesRecycledRows(int size) => WithWindow(decorator =>
    {
        const int visible = 40, seed = 173;
        int samples = Environment.GetEnvironmentVariable("WPFLINKS_PROFILE") == "1" ? 200 : 5;
        var random = new Random(seed);
        var links = new ObservableCollection<Link>();
        for (int i = 0; i < size; i++)
            links.Add(new($"a{i}", $"b{i}"));

        var host = new Canvas();
        var rows = new (BareEndpoint A, BareEndpoint B)[visible];
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = (new(), new());
            Place(host, rows[i].A, links[i].Source, 10, i * 5 + 2);
            Place(host, rows[i].B, links[i].Target, 250, i * 5 + 2);
        }
        Links.SetConnections(host, links);
        Links.SetSelectedLink(host, links[size - 1]);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var dpi = VisualTreeHelper.GetDpi(host);
        var timings = new Sample[samples];
        // Rebind existing containers without a layout pass. Use the same ID sequence for both sizes.
        for (int frame = -5; frame < samples; frame++)
        {
            int offset = random.Next(0, 10_000 - visible);
            for (int i = 0; i < rows.Length; i++)
            {
                Links.SetId(rows[i].A, links[offset + i].Source);
                Links.SetId(rows[i].B, links[offset + i].Target);
            }

            var metrics = new RefreshMetrics();
            overlay.Metrics = metrics;
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            overlay.Refresh();
            long drawn = Stopwatch.GetTimestamp();
            var hit = Links.HitTest(host, new Point(150, 17));
            long picked = Stopwatch.GetTimestamp();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Same(links[offset], hit);
            Assert.Equal(0, metrics.ProjectionPasses);
            Assert.Equal(visible, metrics.RouteVisits);
            Assert.Equal(visible, overlay.DrawingCount);
            Assert.Equal(visible + 2, VisualTreeHelper.GetChildrenCount(overlay));
            Assert.NotNull(overlay.RouteAt(offset + visible - 1));
            if (frame >= 0)
                timings[frame] = new(metrics, drawn - start, picked - drawn, bytes);
        }
        overlay.Metrics = null;
        Assert.Equal(visible, Drawings(overlay).Length);
        output.WriteLine($"profile n={size} visible={visible} seed={seed} frames={samples} " +
            $"host={host.ActualWidth}x{host.ActualHeight} dpi={dpi.PixelsPerInchX} clr={Environment.Version} " +
            $"visuals={VisualTreeHelper.GetChildrenCount(overlay)} visits={timings.Max(s => s.Work.RouteVisits)} " +
            $"projections={timings.Sum(s => s.Work.ProjectionPasses)} draws={timings.Sum(s => s.Work.RouteDraws)}");
        Report("index", x => x.Work.IndexTicks);
        Report("projection", x => x.Work.ProjectionTicks);
        Report("drawing", x => x.Work.DrawingTicks);
        Report("refresh", x => x.Refresh);
        Report("hit", x => x.Hit);
        Report("allocated", x => x.Bytes, bytes: true);

        void Report(string label, Func<Sample, long> selector, bool bytes = false)
        {
            double scale = bytes ? 1 : 1_000_000d / Stopwatch.Frequency;
            var ordered = timings.Select(selector).Order().ToArray();
            double P(double fraction) => ordered[(int)Math.Ceiling(samples * fraction) - 1] * scale;
            output.WriteLine(FormattableString.Invariant(
                $"profile {size} {label} {(bytes ? "B" : "us")} p50={P(.50):F2} p95={P(.95):F2} p99={P(.99):F2}"));
        }
    });

    private readonly record struct Sample(RefreshMetrics Work, long Refresh, long Hit, long Bytes);
}
