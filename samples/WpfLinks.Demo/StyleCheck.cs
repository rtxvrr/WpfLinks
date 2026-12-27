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
        demo.Close();
    }
}
