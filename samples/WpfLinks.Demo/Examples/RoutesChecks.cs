// SPDX-License-Identifier: MPL-2.0
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckRoutes(GalleryWindow gallery)
    {
        var page = await Page<RoutesPage>(gallery, "routes");
        foreach (int i in new[] { 0, 1, 2, 3 })
        {
            page.Algorithm.SelectedIndex = i;
            page.Offset.Value = i * 7 - 14;
            page.Gap.Value = 18 + i * 2;
            await Idle();
            await AtVisualScales(gallery, async dpi =>
            {
                var request = Routing.GetRequest(page.Host, page.Item)!.Value;
                Require(request.PixelsPerDip == dpi, "A custom router received a stale DPI scale.");
                if (i < 2)
                {
                    var route = i == 0 ? RoutesPage.Channel(request) : RoutesPage.Bypass(request);
                    var sample = route[1] + (route[2] - route[1]) * .25;
                    Require(ReferenceEquals(Links.HitTest(page.Host, sample), page.Item), "An intermediate segment missed.");
                }
                Click(page.Check);
                Require(Routing.GetResult(page.Host, page.Item) == (i < 2 ? RouteResult.Custom :
                    i == 2 ? RouteResult.Automatic : RouteResult.Rejected) && page.Picked,
                    $"Picking diverged from the displayed route {i}.");
                Require(Links.BeginKeyboardEdit(page.Host, new("Source", "out")), "Missing custom route source.");
                Links.PreviewKeyboardTarget(page.Host, new("Target", "in"));
                Links.CancelEdit(page.Host);
                Require(Links.GetConnections(page.Host)!.Count == 1, "Cancel affected a committed route.");
                await Idle();
            });
        }
    }
}
