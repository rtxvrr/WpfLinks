// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task SystemPaletteUsesVisibleShapesAndKeepsTheOriginalPath() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var first = new Border { Width = 40, Height = 40 };
        var second = new Border { Width = 40, Height = 40 };
        Place(host, first, "a", 10, 20);
        Place(host, second, "b", 230, 20);
        Links.SetPorts(first, [new Port { Id = "out" }]);
        Links.SetPorts(second, [new Port { Id = "in", Side = Dock.Left }]);
        var link = new Link("a", "b").WithPorts("out", "in");
        Links.SetConnections(host, [link]);
        Links.SetSelectedLink(host, link);
        Links.SetHighContrast(host, false);
        Links.SetHighlightTargets(host, true);
        decorator.Child = host;
        var layer = GetAdorner(host);
        var path = Links.GetPath(host, link);
        GeometryDrawing Stroke() => ((DrawingVisual)VisualTreeHelper.GetChild(layer, 0)).Drawing.Children
            .OfType<GeometryDrawing>().Last();
        Assert.Empty(Stroke().Pen.DashStyle.Dashes);
        Links.SetHighContrast(host, true);
        Assert.Same(path, Links.GetPath(host, link));
        Assert.NotEmpty(Stroke().Pen.DashStyle.Dashes);
        Assert.Same(SystemColors.WindowTextBrush, Stroke().Pen.Brush);
        var ports = (DrawingVisual)VisualTreeHelper.GetChild(layer, 2);
        var marker = (DrawingVisual)ports.Children[1];
        Assert.True(Links.BeginKeyboardEdit(host, new("a", "out")));
        layer.Refresh();
        Assert.Contains(marker.Drawing.Children.OfType<GeometryDrawing>(), draw => draw.Geometry is LineGeometry);
        second.IsEnabled = false;
        layer.Refresh();
        Assert.Contains(marker.Drawing.Children.OfType<GeometryDrawing>(), draw =>
            draw.Geometry is RectangleGeometry && draw.Pen.DashStyle.Dashes.Count > 0);
        Links.CancelEdit(host);
        Links.SetHighContrast(host, false);
        Assert.Same(path, Links.GetPath(host, link));
        Assert.Empty(Stroke().Pen.DashStyle.Dashes);
        Assert.Same(link, Links.GetSelectedLink(host));
    });
}
