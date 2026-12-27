// SPDX-License-Identifier: MPL-2.0
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using WpfLinks.Experimental;

namespace WpfLinks;

internal sealed partial class LinkSession
{
    internal void CrossingsChanged() => overlay.ScheduleBridges();
}

internal sealed partial class LinkAdorner
{
    private DispatcherTimer? bridgeTimer;
    private IEnumerator<int>? bridgeWork;
    private List<DrawingVisual>? clipped;
    private bool bridgesDirty;
    internal int BridgeCandidates { get; private set; }

    internal void ScheduleBridges()
    {
        bridgesDirty = false;
        StopBridges();
        if (retired || activeDraft != null || highlighted < 0 || !Crossings.GetIsEnabled(host)
            || !lines.ContainsKey(highlighted))
            return;

        bridgeTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
        bridgeTimer.Tick += AdvanceBridges;
        bridgeTimer.Start();
    }

    private void StopBridges()
    {
        BridgeCandidates = 0;
        if (bridgeTimer == null && clipped == null)
            return;
        if (bridgeTimer != null)
        {
            bridgeTimer.Stop();
            bridgeTimer.Tick -= AdvanceBridges;
            bridgeTimer = null;
        }
        bridgeWork?.Dispose();
        bridgeWork = null;
        if (clipped != null)
        {
            foreach (var visual in clipped)
                visual.Clip = null;
            clipped = null;
        }
        Crossings.Report(host, 0);
    }

    private void AdvanceBridges(object? sender, EventArgs e)
    {
        if (sender != bridgeTimer)
            return;
        EnsureFresh();
        if (sender != bridgeTimer || bridgeTimer == null)
            return;
        var watch = Stopwatch.StartNew();
        bridgeWork ??= MarkCrossings().GetEnumerator();
        do
        {
            if (!bridgeWork.MoveNext())
            {
                bridgeTimer.Stop();
                bridgeTimer.Tick -= AdvanceBridges;
                bridgeTimer = null;
                int count = gapCount;
                bridgeWork.Dispose();
                bridgeWork = null;
                Crossings.Report(host, count);
                return;
            }
        }
        while (watch.Elapsed.TotalMilliseconds < 2);
        bridgeTimer.Interval = TimeSpan.FromMilliseconds(8);
    }

    private int gapCount;

    private IEnumerable<int> MarkCrossings()
    {
        gapCount = 0;
        var area = new Rect(host.RenderSize);
        var selected = lines[highlighted];
        var top = selected.Measure();
        double radius = Math.Max(7, selected.Width / 2 + 5);
        var activeBounds = selected.Centerline!.Bounds;
        int comparisons = 0;
        foreach (var index in paintOrder)
        {
            if (index == highlighted || index == previewIndex)
                continue;
            var other = lines[index];
            if (!activeBounds.IntersectsWith(other.Centerline!.Bounds))
                continue;
            BridgeCandidates++;
            var under = other.Measure();
            var gaps = new List<Point>();
            for (int i = 1; i < top.Count; i++)
            {
                var bounds = new Rect(top[i - 1], top[i]);
                for (int j = 1; j < under.Count; j++)
                {
                    if (++comparisons % 256 == 0)
                        yield return 0;
                    if (!bounds.IntersectsWith(new Rect(under[j - 1], under[j])) ||
                        Intersect(top[i - 1], top[i], under[j - 1], under[j]) is not { } point ||
                        !area.Contains(point) || NearEnd(top, point) || NearEnd(under, point) ||
                        other.Label is { } label && Rect.Inflate(label.Bounds, radius, radius).Contains(point) ||
                        gaps.Any(p => (p - point).LengthSquared < 4 * radius * radius))
                        continue;
                    gaps.Add(point);
                }
            }
            if (gaps.Count > 0)
            {
                var cuts = new GeometryGroup { FillRule = FillRule.Nonzero };
                foreach (var point in gaps)
                    cuts.Children.Add(new EllipseGeometry(point, radius, radius));
                var clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(area), cuts);
                clip.Freeze();
                other.Visual.Clip = clip;
                (clipped ??= []).Add(other.Visual);
                gapCount += gaps.Count;
            }
            yield return 0;
        }

        bool NearEnd(MeasuredPath line, Point point) =>
            (point - line[0]).Length <= radius + 5 || (point - line[line.Count - 1]).Length <= radius + 5;
    }

    internal static Point? Intersect(Point a, Point b, Point c, Point d)
    {
        var u = b - a;
        var v = d - c;
        double determinant = Vector.CrossProduct(u, v);
        if (Math.Abs(determinant) < .000001)
            return null;
        double x = Vector.CrossProduct(c - a, v) / determinant;
        double y = Vector.CrossProduct(c - a, u) / determinant;
        return x is >= 0 and <= 1 && y is >= 0 and <= 1 ? a + u * x : null;
    }

    private sealed partial class Line
    {
        internal int DrawingRevision { get; private set; }
        internal double Width => pen!.Thickness;
        internal MeasuredPath Measure() => measured ??= new MeasuredPath(previous!.Value);
    }
}
