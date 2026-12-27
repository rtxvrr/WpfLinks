// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task ReplacesOneRecordWithoutProjectingUnrelatedLinks() => WithWindow(decorator =>
    {
        var host = new Canvas();
        Place(host, new BareEndpoint(), "a", 10, 10);
        Place(host, new BareEndpoint(), "b", 240, 10);
        Place(host, new BareEndpoint(), "c", 240, 130);
        var original = new Link("a", "b");
        ObservableCollection<Link> model = [original, new("b", "c")];
        Links.SetConnections(host, model);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var first = overlay.RouteAt(0);
        var metrics = new RefreshMetrics();
        overlay.Metrics = metrics;
        model[0] = original with { Color = Colors.Magenta };
        overlay.EnsureFresh();
        Assert.Equal(1, metrics.RouteVisits);
        Assert.Equal(LinkStatus.NotInCollection, overlay.Status(original));
        model[0] = new("a", "c");
        overlay.EnsureFresh();
        Assert.NotEqual(first, overlay.RouteAt(0));
        Assert.Equal(0, metrics.ProjectionPasses);
        model[0] = new("b", "c");
        overlay.EnsureFresh();
        Assert.Equal(1, metrics.ProjectionPasses);
        Assert.NotEqual(overlay.RouteAt(0), overlay.RouteAt(1));
    });

    [Fact]
    public void IncrementalReplacementsMatchFreshProjection()
    {
        var random = new Random(6691);
        Link Make() => new($"s{random.Next(10)}", $"d{random.Next(10)}");
        var links = new ObservableCollection<Link>(Enumerable.Range(0, 40).Select(_ => Make()));
        var projection = new Projection();
        var reference = new Projection();
        projection.Update(links, _ => false, false);
        for (int step = 0; step < 300; step++)
        {
            int index = random.Next(links.Count);
            var prior = links[index];
            var next = step % 5 == 0 ? prior with { Thickness = step } :
                step % 11 == 0 ? links[0] : step % 13 == 0 ? new Link("bad", "bad") : Make();
            links[index] = next;
            if (!projection.Replace(index, prior, next))
                projection.Update(links, _ => false, false);
            reference.Update(links, _ => false, false);
            for (int i = 0; i < links.Count; i++)
            {
                Assert.Equal(reference[i], projection[i]);
                Assert.Equal(reference.OwnerOf(links[i]), projection.OwnerOf(links[i]));
            }
            foreach (var id in new[] { prior.Source, prior.Target, next.Source, next.Target })
            {
                HashSet<int> actual = [], expected = [];
                projection.Collect(id, actual);
                reference.Collect(id, expected);
                Assert.True(actual.SetEquals(expected));
            }
        }
    }

    [Theory]
    [InlineData(200)]
    [InlineData(1_000)]
    public Task MeasuresSharedEndpointMotion(int visible) => WithWindow(decorator =>
    {
        const int modelSize = 100_000;
        int samples = Environment.GetEnvironmentVariable("WPFLINKS_PROFILE") == "1" ? 300 : 5;
        int seconds = visible == 1_000 && int.TryParse(Environment.GetEnvironmentVariable("WPFLINKS_SOAK"),
            out var duration) ? Math.Clamp(duration, 0, 3600) : 0;
        var model = new ObservableCollection<Link>();
        var host = new Canvas();
        var motion = new TranslateTransform();
        Place(host, new BareEndpoint { RenderTransform = motion }, "hub", 5, 95);
        for (int i = 0; i < modelSize; i++)
        {
            model.Add(new(i < visible ? "hub" : $"s{i}", $"d{i}"));
            if (i < visible)
                Place(host, new BareEndpoint(), model[i].Target, 250, 1 + 185d * i / visible);
        }
        Links.SetConnections(host, model);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var times = new double[samples];
        var bytes = new long[samples];
        int frame = 0;
        void Step()
        {
            motion.Y = ++frame % 120 - 60;
            overlay.Refresh();
        }
        for (int i = 0; i < 12; i++)
            Step();
        var metrics = new RefreshMetrics();
        overlay.Metrics = metrics;
        for (int i = 0; i < samples; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            Step();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes[i] = GC.GetAllocatedBytesForCurrentThread() - before;
            DrainDispatcher();
        }
        overlay.Metrics = null;
        Assert.Equal(0, metrics.ProjectionPasses);
        Assert.Equal(visible * samples, metrics.RouteDraws);
        Assert.Equal(visible, overlay.DrawingCount);
        Array.Sort(times);
        Array.Sort(bytes);
        double P(double q) => times[(int)Math.Ceiling(samples * q) - 1];
        output.WriteLine(FormattableString.Invariant(
            $"fan n={modelSize} active={visible} steps={samples} ms p50={P(.5):F3} p95={P(.95):F3} p99={P(.99):F3} bytes={bytes[samples/2]}"));
        if (seconds == 0)
            return;

        int initial = frame;
        long baseline = GC.GetTotalMemory(true);
        var clock = Stopwatch.StartNew();
        int checkpoint = 60;
        while (clock.Elapsed.TotalSeconds < seconds)
        {
            Step();
            DrainDispatcher();
            Assert.Equal(visible, overlay.DrawingCount);
            if (clock.Elapsed.TotalSeconds >= checkpoint)
            {
                output.WriteLine($"soak second={checkpoint} managed={GC.GetTotalMemory(true)} drawings={overlay.DrawingCount}");
                checkpoint += 60;
            }
            Thread.Sleep(25);
        }
        output.WriteLine($"soak seconds={seconds} steps={frame - initial} before={baseline} after={GC.GetTotalMemory(true)}");
    });
}
