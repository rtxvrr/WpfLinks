// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckBridge(GalleryWindow gallery)
    {
        var page = await Page<BridgePage>(gallery, "bridge");
        var host = page.Host;
        await WaitForGap();
        var svgData = System.Text.Encoding.UTF8.GetString(SceneSvg.Render(LinkScene.Capture(host)));
        Require(svgData.Contains("<clipPath") && svgData.Contains("clip-path="), "SVG omitted the bridge clip.");
        var bounds = Links.GetPath(host, page.Second)!.Bounds;
        var point = bounds.TopLeft + (bounds.BottomRight - bounds.TopLeft) * .5;
        Require(Links.HitTest(host, point) == page.First, "The selected diagonal lost the crossing.");
        Click(page.Up);
        await WaitForGap();
        Require(Links.HitTest(host, point) == page.Second, "The other diagonal did not move above the crossing.");
        Click(page.Along);
        Links.Synchronize(host);
        await Task.Delay(180);
        Require(Crossings.GetCount(host) == 0, "A shared port gained a gap.");
        Click(page.Down);
        await WaitForGap();
        for (int i = 0; i < 50; i++)
        {
            page.Move.Value = -60 + 2 * i;
            Links.Synchronize(host);
            var extent = Links.GetPath(host, page.First)!.Bounds;
            Point pick = extent.TopLeft + (extent.BottomRight - extent.TopLeft) * .25;
            Require(Crossings.GetCount(host) == 0 && Links.HitTest(host, pick) == page.First,
                "Motion left a gap or moved the hit target.");
        }
        await WaitForGap();
        page.ShowGaps.IsChecked = false;
        await Idle();
        Require(Crossings.GetCount(host) == 0, "Disabling bridges left a clip.");

        async Task WaitForGap()
        {
            Links.Synchronize(host);
            for (int i = 0; i < 70 && Crossings.GetCount(host) == 0; i++)
                await Task.Delay(30);
            Require(Crossings.GetCount(host) == 1, "The two diagonals must have one marked crossing.");
        }
    }
}
