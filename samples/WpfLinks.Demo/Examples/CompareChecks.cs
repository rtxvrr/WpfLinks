// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckComparison(GalleryWindow gallery)
    {
        var page = await Page<ComparePage>(gallery, "compare");
        Require(page.Changes.Count == 3 && page.Changes.Select(x => x.Change).Distinct().Count() == 3,
            "Expected one addition, one removal and one reconnection.");
        page.Report.SelectedIndex = page.Changes.ToList().FindIndex(c => c.Change == LinkChange.Removed);
        await Idle();
        Require(page.Original.IsChecked == true && Links.GetSelectedLink(page.Host)?.Id == "L2",
            "The removed record was not shown in the saved snapshot.");
        page.WithIds.IsChecked = false;
        Require(page.Changes.Count == 4 && page.Changes.All(c => c.Change != LinkChange.Reconnected),
            "An anonymous reconnection was inferred.");
        page.WithIds.IsChecked = true;
        Click(page.Revert);
        Click(page.Reverse);
        Click(page.Restyle);
        page.Zoom.Value = .77;
        page.Inputs.IsExpanded = false;
        await Idle();
        Require(page.Changes.Count == 0 && Links.GetConnections(page.Host)!.All(link =>
            Links.GetPath(page.Host, link) != null), "A view-only operation changed the logical diff.");
    }
}
