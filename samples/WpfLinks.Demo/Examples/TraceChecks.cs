// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckTrace(GalleryWindow gallery)
    {
        var page = await Page<TracePage>(gallery, "trace");
        void Check(params string[] ids) => Require(page.Trace.Select(link => link.Id).SequenceEqual(ids),
            $"Wrong directed walk at depth {page.Depth.SelectedIndex + 1}.");
        Check("video");
        int passes = page.Host.Passes;
        page.Depth.SelectedIndex = 1;
        await Idle();
        Check("video", "stream", "archive");
        page.Depth.SelectedIndex = 2;
        await Idle();
        Check("video", "stream", "archive", "loop");
        Require(page.Host.Passes == passes, $"Depth caused {page.Host.Passes - passes} extra arrange passes.");
        page.Fold.IsChecked = true;
        page.Depth.SelectedIndex = 3;
        await Idle();
        Check("video", "stream", "archive", "loop");
        Require(page.Trace.All(link => Links.GetPath(page.Host, link) != null), "The hidden hop disappeared.");
        page.Origin.SelectedIndex = 1;
        Check("audio", "backup");
        Console.WriteLine("Trace: cyclic graph, depths 1 through 4, zero extra host arrangements.");
    }
}
