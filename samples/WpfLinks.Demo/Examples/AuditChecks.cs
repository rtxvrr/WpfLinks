// SPDX-License-Identifier: MPL-2.0
using System.Windows.Controls;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckAudit(GalleryWindow gallery)
    {
        var view = await Page<AuditPage>(gallery, "audit");
        var before = view.Model;
        Require(view.Counts == (1000, 500, 500) && view.Filtered.Length == 5000, "Invalid full model counts.");
        var scroll = ExplorerWindow.Descendants(view.Rows).OfType<ScrollViewer>().First();
        scroll.ScrollToBottom();
        await Idle();
        Require(scroll.VerticalOffset > 0 && view.Counts == (1000, 500, 500), "Scrolling changed the audit.");
        Click(view.Next);
        view.GroupBox.IsExpanded = false;
        view.ExtraRule.IsChecked = true;
        await Idle();
        Require(view.Counts == (1000, 500, 1000), "A new rule changed missing or multi-target totals.");
        view.GroupBox.IsExpanded = true;
        view.Kind.SelectedIndex = 3;
        Require(view.Filtered.Length == 1000 && view.Filtered.All(r => r.Routes[0].Target is "Locked" or "Reserve"),
            "The conflicts list contains a valid row.");
        view.Kind.SelectedIndex = 2;
        Require(view.Filtered.Length == 500 && view.Filtered.All(r => r.Routes.Length == 2), "Bad multi-target filter.");
        view.Kind.SelectedIndex = 1;
        view.Search.Text = "5000";
        Require(view.Filtered.Length == 1 && view.Filtered[0].Routes.Length == 0, "Could not reach an offscreen issue.");
        Click(view.Fix);
        Require(view.Counts == (999, 500, 1000) && view.Filtered.Length == 0, "Repair changed another entry.");
        Click(view.Undo);
        Require(ReferenceEquals(before, view.Model) && view.Counts == (1000, 500, 1000), "Undo did not restore the model.");
        Console.WriteLine("Audit: 5,000 rows, 1,000 missing, 500 multiple, 500 or 1,000 rule violations.");
    }
}
