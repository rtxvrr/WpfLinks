// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckApprovals(GalleryWindow gallery)
    {
        var page = await Page<ApprovalPage>(gallery, "approve");
        var saved = page.Saved[0];
        Click(page.Send);
        await Idle();
        var pending = page.Pending!;
        Require(page.Saved.Count == 1 && Links.GetLabel(page.Host, pending.Proposal)?.Text == "Waiting" &&
            Links.GetPath(page.Host, saved) != null, "Pending route replaced the saved data.");
        Links.SetSelectedLink(page.Host, saved);
        Require(ReferenceEquals(Links.GetSelectedLink(page.Host), saved), "Selection blocked during approval.");
        Click(page.Cancel);
        page.Reply(pending, true);
        Click(page.Send);
        Click(page.Reject);
        Require(page.Saved.Count == 1 && page.Pending == null, "Cancelled or declined link was written.");
        Click(page.Send);
        Click(page.Revise);
        Click(page.Approve);
        Require(page.Saved.Count == 1, "Approval ignored a version change.");
        Click(page.Send);
        page.Missing.IsChecked = true;
        Click(page.Approve);
        Require(page.Saved.Count == 1 && page.PreviewRow.Visibility == Visibility.Collapsed, "A removed row came back.");
        Click(page.Race);
        var second = page.Pending!;
        await page.RaceTask;
        page.Reply(second, true);
        await Idle();
        Require(page.Saved.Count == 2 && page.Saved[1].Target == "Archive" && page.Pending == null &&
            Links.GetLabel(page.Host, second.Proposal) == null && Links.GetStatus(page.Host, second.Proposal) == LinkStatus.Visible,
            "The reordered approvals duplicated a write or left a pending route.");
        Console.WriteLine("Approvals: reversed, stale, removed, cancelled, repeated and rejected replies passed.");
    }
}
