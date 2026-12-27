// SPDX-License-Identifier: MPL-2.0
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckAccessibility(ExplorerWindow demo)
    {
        demo.SearchBox.Text = "камера";
        await Idle();
        Require(demo.Results.Items.Count == 2, "Both camera ports should be listed.");
        string Name(int index)
        {
            var item = (ListBoxItem)demo.Results.ItemContainerGenerator.ContainerFromIndex(index);
            var peer = UIElementAutomationPeer.CreatePeerForElement(item);
            return peer?.GetName() ?? "";
        }
        string video = Name(0), audio = Name(1);
        Require(video.Contains("port Video") && video.Contains("To Preview") &&
            audio.Contains("port Audio") && audio.Contains("To Mix bus") &&
            video.Contains("closed group Capture") && audio.Contains("closed group Control room"),
            $"Unclear accessible names. {video} / {audio}");
        int count = demo.RejectionAnnouncements;
        var duplicate = demo.Connections[0] with { };
        Require(!Links.Create(demo.Surface, duplicate).IsAllowed, "Duplicate accepted.");
        await Idle();
        Require(demo.RejectionAnnouncements == count + 1, "The first error did not issue one notification.");
        Links.Create(demo.Surface, duplicate);
        Links.ClearResult(demo.Surface);
        await Idle();
        Require(demo.RejectionAnnouncements == count + 2, "A repeated error was deduplicated or announced twice.");
    }
}
