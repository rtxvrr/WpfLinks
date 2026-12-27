// SPDX-License-Identifier: MPL-2.0
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckMaze(GalleryWindow gallery)
    {
        var page = await Page<MazePage>(gallery, "maze");
        await Settled();
        Require(page.Path?.Status == ObstacleStatus.Found && page.Path.Points.Count >= 4 &&
            Routing.GetResult(page.Host, page.Item) == RouteResult.Custom, "The maze path did not reach the other port.");
        await AtVisualScales(gallery, async dpi =>
        {
            await Settled();
            Require(Routing.GetRequest(page.Host, page.Item)?.PixelsPerDip == dpi &&
                Routing.GetResult(page.Host, page.Item) == RouteResult.Custom &&
                page.Path?.Status == ObstacleStatus.Found,
                $"The obstacle search left stale walls or a fallback at {dpi:P0}.");
        });
        await Settled();
        var scene = LinkScene.Capture(page.Host);
        var stroke = scene.Paths.Single();
        Require(stroke.EndMarker != null, "A marker should fit the last wall exit.");
        var route = PathGeometry.CreateFromGeometry(stroke.Stroke).Figures.Single();
        var lastPoint = route.StartPoint;
        foreach (var segment in route.Segments)
        {
            var points = segment is PolyLineSegment runs
                ? runs.Points.AsEnumerable() : [((LineSegment)segment).Point];
            foreach (var point in points)
            {
                Require(Math.Min(Math.Abs(point.X - lastPoint.X), Math.Abs(point.Y - lastPoint.Y)) < .001,
                    "The exported stroke took a diagonal shortcut near a wall.");
                lastPoint = point;
            }
        }
        page.Block.IsChecked = true;
        await Settled();
        Require(page.Path?.Status == ObstacleStatus.Blocked &&
            Routing.GetResult(page.Host, page.Item) == RouteResult.Automatic, "A sealed wall accepted a path.");
        page.Expire.IsChecked = true;
        await Settled();
        Require(page.Path?.Status == ObstacleStatus.TimedOut, "A zero budget started a search.");
        page.Block.IsChecked = false;
        page.Expire.IsChecked = false;
        await Settled();
        int applied = page.Applied, discarded = page.Discarded;
        Click(page.Burst);
        await Settled();
        Require(page.Path?.Status == ObstacleStatus.Found && page.Applied == applied + 1 &&
            page.Discarded >= discarded + 23, "An older request overwrote a newer wall position.");

        Click(page.Hold);
        var delayed = page.Latest;
        for (int i = 0; i < 80 && !page.Holding; ++i)
            await Task.Delay(20);
        Require(page.Holding, "The worker never delivered the held route.");
        page.Block.IsChecked = true;
        await Settled();
        var blocked = page.Path;
        applied = page.Applied;
        discarded = page.Discarded;
        Click(page.Hold);
        await delayed;
        Require(blocked?.Status == ObstacleStatus.Blocked && ReferenceEquals(page.Path, blocked) &&
            page.Applied == applied && page.Discarded == discarded + 1 &&
            Routing.GetResult(page.Host, page.Item) == RouteResult.Automatic,
            "An old successful path crossed a newly closed corridor.");
        Console.WriteLine("Obstacle routing: 24 rapid moves, closed corridor, timeout and late success passed.");

        async Task Settled()
        {
            await Idle();
            await page.Latest;
            await Idle();
        }
    }
}
