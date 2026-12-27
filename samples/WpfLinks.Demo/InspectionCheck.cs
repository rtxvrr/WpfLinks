// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckMarker()
    {
        var demo = new ExplorerWindow(stress: true);
        var host = demo.Surface;
        demo.Connections.Clear();
        for (int i = 0; i < 30; i++)
            demo.Connections.Add(i % 2 == 0
                ? new Link("Feed 6", $"Output {2000 + i}").WithPorts("Out", "In")
                : new Link($"Output {2000 + i}", "Feed 6").WithPorts("In", "Out"));
        ShowOffScreen(demo);
        await Idle();
        var near = ExplorerWindow.Descendants(demo.StressLeft).OfType<ScrollViewer>().First();
        near.ScrollToVerticalOffset(46);
        await Idle();
        var offset = near.VerticalOffset;
        string?[] Realized() => ExplorerWindow.Descendants(host).Select(Links.GetId).Where(id => id != null).ToArray();
        var before = Realized();
        var marker = ((IVirtualLinkLayout)demo).Locate("Output 2000", "In")!.Value.Position;
        var options = Links.InspectAt(host, marker);
        Require(options.Count == 30 && options.Where((x, i) => x.RemoteSource != (i % 2 != 0)).Count() == 0,
            $"One marker should reach all 30 records in both directions. Got {options.Count}.");
        Links.GetInspectCommand(host)!.Execute(options);
        await Idle();
        Require(demo.Results.Items.Count == 30 && before.SequenceEqual(Realized()),
            "Opening the marker changed the realized rows.");
        for (int i = 0; i < 30; ++i)
        {
            demo.SearchBox.Text = $"Output {2000 + i}";
            Require(demo.Results.Items.Count == 1 && demo.Results.SelectedItem is ExplorerWindow.Match match &&
                match.Detail.Contains("below") && ReferenceEquals(match.Link, demo.Connections[i]) &&
                ReferenceEquals(Links.GetPreviewLink(host), match.Link), "The marker did not preview the remote row.");
        }
        demo.RevealResult.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Idle();
        Require(near.VerticalOffset == offset && Realized().Contains("Output 2029") &&
            ReferenceEquals(Links.GetSelectedLink(host), demo.Connections[29]), "The wrong list was scrolled.");
        demo.AllResults.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(Links.GetPreviewLink(host) == null, "A stale preview survived.");
        demo.Connections.Add(new Link("Rack 1", "Hub 1").WithPorts("Group", "Group"));
        demo.JumpTopButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Idle();
        demo.SearchBox.Text = "Feed 6";
        demo.Results.SelectedIndex = 0;
        demo.FocusSide.SelectedIndex = 2;
        demo.FocusButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(demo.FocusCounts == (1, 30, 30), $"Unexpected group counts {demo.FocusCounts}.");
        demo.Sources[0].IsExpanded = false;
        await Idle();
        Require(demo.FocusCounts == (1, 30, 31), $"Collapse lost descendants {demo.FocusCounts}.");
        demo.FocusButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(Links.GetFocusFilter(host) == null, "Focus did not reset.");
        demo.Close();
    }
}
