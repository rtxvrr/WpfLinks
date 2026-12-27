// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckSelection(GalleryWindow gallery)
    {
        var page = await Page<SelectionPage>(gallery, "selection");
        var initial = Links.GetSelectedLinks(page.Host);
        Require(initial.Count == 2 && page.Rows.SelectedItems.Count == 2, "Expected two selected routes.");
        Click(page.Reload);
        await Idle();
        var current = Links.GetSelectedLinks(page.Host);
        Require(current.Select(x => x.Id).SequenceEqual(initial.Select(x => x.Id)) &&
            !ReferenceEquals(initial[0], current[0]), "Reload lost the selected record IDs.");
        Require(page.Rows.SelectedItems.Count == 2 && current.All(x => Links.GetPath(page.Host, x) != null),
            "Reload lost the rows or their paths.");
        Click(page.Redirect);
        await Idle();
        Require(Links.GetSelectedLinks(page.Host).All(x => x.Target == "Reserve") &&
            page.Model.Single(x => x.Id == "L-01").Target == "Mixer", "Redirect changed the wrong parallel route.");
        Click(page.Remove);
        await Idle();
        Require(page.Model.Count == 3 && page.Rows.SelectedItems.Count == 0, "Delete left a selected record.");
        Click(page.Undo);
        Click(page.Undo);
        await Idle();
        Require(page.Model.Count == 5 && Links.GetSelectedLinks(page.Host).SequenceEqual(current),
            "Undo did not restore the selected records.");
        page.Rows.UnselectAll();
        page.Rows.SelectedItems.Add(page.Model[0]);
        await Idle();
        Require(ReferenceEquals(Links.GetSelectedLink(page.Host), page.Model[0]), "Row selection did not reach the host.");
        page.Chain.IsChecked = false;
        await Idle();
        Require(!Links.GetHighlightChain(page.Host), "The chain switch did not change the host.");
        Console.WriteLine("Link selection: reload, parallel routes, redirect, delete, undo and row selection passed.");
    }
}
