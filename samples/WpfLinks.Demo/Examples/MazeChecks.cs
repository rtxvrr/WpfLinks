// SPDX-License-Identifier: MPL-2.0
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

        async Task Settled()
        {
            await Idle();
            await page.Latest;
            await Idle();
        }
    }
}
