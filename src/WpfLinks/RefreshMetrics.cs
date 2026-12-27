// SPDX-License-Identifier: MPL-2.0
using System.Diagnostics;

namespace WpfLinks;

// Tests attach a counter to one overlay. Ordinary windows never allocate a log or read a clock.
internal sealed class RefreshMetrics
{
    internal int IndexPasses, ProjectionPasses, ParentPasses, RouteVisits;
    internal int PickVisits, StrokeTests, RouteDraws;
    internal long IndexTicks, ProjectionTicks, DrawingTicks;
    private long start;

    internal void Start() => start = Stopwatch.GetTimestamp();

    internal void EndIndex()
    {
        IndexPasses++;
        IndexTicks += Stopwatch.GetTimestamp() - start;
    }

    internal void EndProjection()
    {
        ProjectionPasses++;
        ProjectionTicks += Stopwatch.GetTimestamp() - start;
    }

    internal void EndDrawing() => DrawingTicks += Stopwatch.GetTimestamp() - start;
}
