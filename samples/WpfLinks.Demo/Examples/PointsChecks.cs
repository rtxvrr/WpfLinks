// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckPoints(GalleryWindow gallery)
    {
        var page = await Page<PointsPage>(gallery, "points");
        var host = page.Host;
        var item = page.Item;
        RouteRequest Current() => Routing.GetRequest(host, item)!.Value;
        Require(page.Points.Count == 3 && Routing.GetResult(host, item) == RouteResult.Custom,
            "The three manual points did not load.");
        var initial = Current();
        var original = page.Points.ToArray();
        Click(page.Scroll);
        page.Narrow.IsChecked = true;
        await Idle();
        var next = Current();
        Require(next.Start.Y < initial.Start.Y - 60 && next.End.X < initial.End.X - 60,
            "Scroll or resize did not move the endpoints.");
        for (int i = 0; i < original.Length; ++i)
        {
            var displacement = i == 0 ? next.Start - initial.Start : i == 2 ? next.End - initial.End : default;
            Point expected = original[i].Resolve(initial) + displacement;
            var grip = page.Tools.Children[i];
            var actual = grip.TranslatePoint(new Point(13, 13), page.Tools);
            Require((actual - expected).Length <= 1 && Links.GetPath(host, item)!.StrokeContains(
                new Pen(Brushes.Black, 2), expected), "A waypoint left its coordinate system.");
        }
        var thumb = (Thumb)page.Tools.Children[1];
        var saved = page.Points[1].Resolve(next);
        thumb.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        thumb.RaiseEvent(new DragDeltaEventArgs(24, -12) { RoutedEvent = Thumb.DragDeltaEvent });
        thumb.RaiseEvent(new DragCompletedEventArgs(24, -12, false) { RoutedEvent = Thumb.DragCompletedEvent });
        var moved = page.Points[1].Resolve(next);
        Require((moved - saved - new Vector(24, -12)).Length <= 1, "The grip moved by the wrong delta.");
        page.Origin.SelectedIndex = 3;
        Require(page.Points[1].Origin != WaypointOrigin.Host && (moved - page.Points[1].Resolve(next)).Length < .01,
            "Rebasing a grip changed its position.");
        Click(page.Undo);
        Click(page.Undo);
        Require(page.Points.SequenceEqual(original), "Undo did not restore the original point offsets.");
        await Idle();
        thumb.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        thumb.RaiseEvent(new DragDeltaEventArgs(-31, 5) { RoutedEvent = Thumb.DragDeltaEvent });
        thumb.RaiseEvent(new DragCompletedEventArgs(-31, 5, true) { RoutedEvent = Thumb.DragCompletedEvent });
        Require(page.Points.SequenceEqual(original), "Cancel left a partially moved waypoint.");
        page.Viewer.ScrollToVerticalOffset(340);
        await Idle();
        Require(Links.GetPath(host, item) == null && !page.Tools.IsVisible, "A hidden route kept its grips.");
        Click(page.Scroll);
        await Idle();
        Require(page.Tools.IsVisible && page.Points.SequenceEqual(original), "Scrolling back lost route data.");
        Click(page.Auto);
        var automatic = PathGeometry.CreateFromGeometry(Links.GetPath(host, item)!);
        Click(page.Add);
        Click(page.Remove);
        var restored = PathGeometry.CreateFromGeometry(Links.GetPath(host, item)!);
        Require(page.Points.Count == 0 && Routing.GetResult(host, item) == RouteResult.Automatic &&
            restored.Bounds == automatic.Bounds && restored.Figures.ToString() == automatic.Figures.ToString(),
            "Removing the last point left a custom segment.");
    }
}
