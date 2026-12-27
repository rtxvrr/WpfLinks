// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckAdapters(GalleryWindow window)
    {
        var page = await Page<AdaptersPage>(window, "adapters");
        var first = page.Routes[0];
        var far = page.Routes[5];
        Require(page.Sources.Items.Count == 50000 && page.Targets.Items.Count == 50000 &&
            page.Routes.Count == 200, "The nested model is incomplete.");
        var host = page.Host;
        var layout = page.Layout;
        await CheckEnds(first);
        Require(layout.Locate(far.Source, "out") is { } below && below.Position.Y > host.ActualHeight / 2 &&
            layout.Locate(far.Source, "in") == null, "Incorrect virtual source edge or port.");
        Click(page.CollapseAll);
        await Idle();
        Require(page.Sources.Items.Count == 100 && page.Targets.Items.Count == 100 &&
            Links.GetBundleMembers(host, first).Count >= 5, "Three collapsed levels did not project to the root.");
        Click(page.Reverse);
        page.Filter.IsChecked = true;
        await Idle();
        Require(!layout.Reveal(far) && layout.Locate("R100", "out") == null &&
            page.Sources.Items.Count == 50, "A filtered row remained available.");
        page.Selection.SelectedItem = far;
        Click(page.ShowEnds);
        await CheckEnds(far);
        Require(page.Filter.IsChecked == false && page.Sources.Items.Count == 228 &&
            page.Targets.Items.Count == 228, "Reveal did not expand exactly the three ancestors on each side.");
        Click(page.Reverse);
        Click(page.ShowEnds);
        await CheckEnds(far);
        Require(layout.Locate("R001", "out") is { } above && above.Position.Y < host.ActualHeight / 2,
            "The virtual boundary remained at the old edge after sorting.");
        page.Selection.SelectedItem = first;
        Click(page.ShowEnds);
        await CheckEnds(first);
        Require(ReferenceEquals(page.Routes[0], first) && ReferenceEquals(page.Routes[5], far) &&
            ReferenceEquals(Links.GetSelectedLink(host), first), "Navigation replaced the selected connection.");
        Console.WriteLine("Nested lists: 2 × 50,000 rows, 200 links, collapse, sort, filtering and original ports passed.");

        async Task CheckEnds(Link link)
        {
            await Idle();
            var state = Links.GetStatus(host, link);
            Require(state == LinkStatus.Visible, $"Expected both ports for {link.Id}, found {state}.");
            var figure = PathGeometry.CreateFromGeometry(Links.GetPath(host, link)!).Figures[0];
            Point start = figure.StartPoint;
            Point end = (figure.Segments[^1]) switch
            {
                BezierSegment curve => curve.Point3,
                LineSegment line => line.Point,
                PolyBezierSegment curves => curves.Points[^1],
                PolyLineSegment lines => lines.Points[^1],
                _ => throw new InvalidOperationException("Unexpected path segment.")
            };
            Require((start - Position(page.Sources, link.Source, true)).Length <= 1 &&
                (end - Position(page.Targets, link.Target, false)).Length <= 1,
                $"Recycled port alignment failed for {link.Id}.");
        }

        Point Position(ItemsControl view, string id, bool right)
        {
            var elements = ExplorerWindow.Descendants(view).ToArray();
            Require(elements.OfType<ListBoxItem>().Count() is > 0 and < 150, "The lists lost virtualization.");
            var owner = elements.Single(element => Links.GetId(element) == id);
            return owner.TranslatePoint(new Point(right ? owner.ActualWidth : 0, owner.ActualHeight / 2), host);
        }
    }
}
