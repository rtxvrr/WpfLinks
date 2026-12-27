// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfLinks.Demo;

internal static partial class DemoCheck
{
    private static async Task CheckStyle()
    {
        var demo = new ExplorerWindow();
        ShowOffScreen(demo);
        await Idle();
        demo.StylesTab.IsChecked = true;
        demo.SymbolPicker.SelectedIndex = 1;
        demo.RoutePicker.SelectedIndex = 0;
        demo.DataStyleToggle.IsChecked = true;
        demo.StatePicker.SelectedIndex = 3;
        await Idle();
        var host = demo.Surface;
        var link = demo.Connections[0];
        var camera = ExplorerWindow.Descendants(host).Single(x => Links.GetId(x) == "Studio camera");
        Require(Links.GetPorts(camera)!.All(p => p.Symbol != null && !p.Symbol.Bounds.IsEmpty),
            "Changing the symbol did not update existing ports.");
        Require(ReferenceEquals(Links.GetStyleResolver(host)!(link), demo.Resources["Conflict"]),
            "The state picker did not resolve a resource.");
        demo.Unselect.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Idle();
        var layer = AdornerLayer.GetAdornerLayer(host).GetAdorners(host).Single(a => a.GetType().Assembly == typeof(Links).Assembly);
        var visual = (DrawingVisual)VisualTreeHelper.GetChild(layer, 0);
        var stroke = visual.Drawing.Children.OfType<GeometryDrawing>().Last().Pen;
        Require(stroke.Thickness == 3.5 && Links.GetSelectedLink(host) == null, "Selection changed the domain style.");
        demo.SymbolPicker.SelectedIndex = 0;
        demo.DataStyleToggle.IsChecked = false;
        await Idle();
        Require(Links.GetStyleResolver(host) == null && Links.GetPorts(camera)!.All(p => p.Symbol == null),
            "The default style could not be restored.");
        demo.StartPicker.SelectedItem = LinkMarker.Ring;
        demo.EndPicker.SelectedItem = LinkMarker.Arrow;
        demo.Dashes.IsChecked = true;
        await Idle();
        Links.Synchronize(host);
        var art = visual.Drawing.Children.OfType<GeometryDrawing>().ToArray();
        Require(art.Length >= 3 && art[^2].Geometry is GeometryGroup && art[^1].Pen == null &&
            (SystemParameters.HighContrast || art[0].Pen.DashStyle.Dashes.Count > 0), "Independent markers did not render. " +
                string.Join(", ", art.Select(a => $"{a.Geometry.GetType().Name} dashes={a.Pen?.DashStyle?.Dashes.Count}")));
        demo.CaptionPicker.SelectedIndex = 2;
        demo.CaptionWidth.Value = 48;
        Require(Links.GetLabel(host, link) == null, "A selected-only caption appeared without a selection.");
        demo.RoutePicker.SelectedIndex = 0;
        await Idle();
        Require(Links.GetLabel(host, link) is { } label && label.Text.EndsWith('…') && label.Bounds.Width <= 58,
            "The caption was not truncated.");
        demo.OnlySelection.IsChecked = false;
        demo.Unselect.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Idle();
        Require(demo.Connections.All(item => Links.GetLabel(host, item) != null), "Captions disappeared.");
        demo.Close();
    }
}
