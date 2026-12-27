// SPDX-License-Identifier: MPL-2.0
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckBranch(GalleryWindow gallery)
    {
        var page = await Page<BranchPage>(gallery, "branches");
        var host = page.Host;
        var source = page.Routes.ToArray();
        var stem = Branches.GetTrunk(host, source[0]);
        var label = Branches.GetCountLabel(host, source[0]);
        Require(stem != null && label is { Text: "100" }, "The trunk does not represent every input.");
        var snapshot = LinkScene.Capture(host);
        Require(snapshot.Paths.Count == 101 && snapshot.Paths.All(p => p.Label == null),
            "An unlabeled SVG should have exactly 100 branches and one shared trunk.");
        Require(snapshot.Paths.Count(path => path.Opacity == 1) == 2 && snapshot.Paths.Last().Opacity == 1,
            "The selected path must include its shared segment.");
        page.Dim.IsChecked = false;
        Require(LinkScene.Capture(host).Paths.All(path => path.Opacity == 1), "Clearing focus left a dimmed part.");
        page.Dim.IsChecked = true;
        var point = label!.Value.Bounds.TopLeft + (label.Value.Bounds.BottomRight - label.Value.Bounds.TopLeft) * .5;
        var choices = Links.InspectAt(host, point);
        Require(choices.Count == 100 && choices.Select(c => c.Link).SequenceEqual(source), "Incomplete branch list.");
        Links.GetInspectCommand(host)!.Execute(choices);
        for (int i = 0; i < source.Length; i++)
        {
            page.Recipients.SelectedIndex = i;
            Require(ReferenceEquals(Links.GetSelectedLink(host), source[i]) &&
                ReferenceEquals(Branches.GetTrunk(host, source[i]), stem) && Links.GetPath(host, source[i]) != null,
                $"Input {i + 1} lost its original record or shared geometry.");
        }
        page.EnabledTrunk.IsChecked = false;
        await Idle();
        Require(Branches.GetTrunk(host, source[0]) == null && source.Length == page.Routes.Count &&
            source.Zip(page.Routes).All(pair => ReferenceEquals(pair.First, pair.Second)), "Changing presentation edited the model.");
        page.EnabledTrunk.IsChecked = true;
        await Idle();
        Click(page.First);
        Require(Links.GetSelectedLink(host) == source[0] && Branches.GetTrunk(host, source[0]) != null,
            "The shared path did not return.");
    }
}
