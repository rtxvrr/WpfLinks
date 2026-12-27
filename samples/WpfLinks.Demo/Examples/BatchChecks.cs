// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static void Click(Button button)
    {
        Require(button.IsEnabled, $"{button.Content} is disabled.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static async Task CheckBatch(GalleryWindow gallery)
    {
        var page = await Page<BatchPage>(gallery, "batch");
        var before = page.Model;
        Require(page.Plan is { Valid: 85, Duplicates: 10, Rejected: 5 } && before.Length == 10,
            "The 100-pair preview did not match the model.");
        var staged = page.Plan!.Items[1].Proposal;
        page.Tracks.ScrollIntoView(page.Tracks.Items[1]);
        await Idle();
        Require(Links.GetPath(page.Host, staged) != null, "Preview lost a selected row.");
        Click(page.Atomic);
        Require(ReferenceEquals(before, page.Model), "An invalid atomic batch committed.");
        Click(page.Cancel);
        Require(ReferenceEquals(before, page.Model) && Links.GetPath(page.Host, staged) == null, "Cancel wrote a proposal.");
        Click(page.Preview);
        Click(page.Partial);
        Require(page.Model.Length == 95 && page.Model.Select(x => x.Source).Distinct().Count() == 95,
            "Partial mode did not add exactly 85 valid links.");
        Click(page.Undo);
        Require(before.SequenceEqual(page.Model, ReferenceEqualityComparer.Instance), "Undo changed the order.");
        page.Destination.SelectedIndex = 1;
        page.Tracks.UnselectAll();
        page.Tracks.SelectedItems.Add(page.Tracks.Items[3]);
        page.Tracks.SelectedItems.Add(page.Tracks.Items[9]);
        Click(page.Preview);
        Click(page.Atomic);
        Require(page.Model.Length == 12 && page.Model[^1].Target == "Spare bus", "The chosen subset did not commit.");
        Click(page.Undo);
        Console.WriteLine("Batch: 85 valid, 10 duplicates, 5 locked. Atomic, partial, cancel and undo passed.");
    }
}
