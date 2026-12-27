// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Media;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckCompactDisplays()
    {
        var area = new Size(800, 480);
        foreach (var window in new Window[] { new ExplorerWindow(true), new GalleryWindow("input"), new MainWindow() })
        {
            DemoSize.Fit(window, area);
            ShowOffScreen(window);
            try
            {
                await Idle();
                Require(window.ActualWidth <= area.Width && window.ActualHeight <= area.Height,
                    "A compact demo window exceeded the work area.");
                if (window is ExplorerWindow explorer)
                {
                    explorer.GesturePicker.SelectedIndex = 3;
                    explorer.StatsTab.IsChecked = true;
                    await Idle();
                    Require(Inside(explorer.ButtonPicker) && Inside(explorer.DeleteButton) && Inside(explorer.Snapshot),
                        "Compact layout clipped an explorer control.");
                    Require(ExplorerWindow.Descendants(explorer.Surface).Count(e => Links.GetId(e) != null) is > 5 and < 150,
                        "Fitting the explorer unbounded the virtual lists.");
                    var link = (Link)explorer.RoutePicker.SelectedItem;
                    var curve = Links.GetPath(explorer.Surface, link);
                    Require(curve != null, "The compact explorer lost its selected path.");
                    PathGeometry.CreateFromGeometry(curve!).GetPointAtFractionLength(.5, out var middle, out _);
                    var mapped = window.TranslatePoint(explorer.Surface.TranslatePoint(middle, window), explorer.Surface);
                    Require((mapped - middle).Length <= 1 && ReferenceEquals(Links.HitTest(explorer.Surface, mapped), link),
                        "A scaled pick missed the selected curve.");
                }
                else if (window is GalleryWindow gallery)
                {
                    var input = await Page<InputPage>(gallery, "input");
                    input.Scale.SelectedIndex = 3;
                    await Idle();
                    Require(input.MeasurePorts() <= 1 && Inside(input.ClearReport), "The compact fixture missed a port.");
                    window.Width = 1230;
                    window.Height = 810;
                    await Idle();
                    Require(input.MeasurePorts() <= 1 && Inside(input.ClearReport), "Restoring the gallery lost a port.");
                }
                else if (window is MainWindow audio)
                    Require(Inside(audio.Reset) && Links.GetPath(audio.Surface, audio.Connections[0]) != null,
                        "The compact audio example lost its first link or reset control.");

                bool Inside(FrameworkElement element) =>
                    element.IsVisible && new Rect(window.RenderSize).Contains(
                        element.TransformToAncestor(window).TransformBounds(new Rect(element.RenderSize)));
            }
            finally { window.Close(); }
        }
    }
}
