// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task MeasuresHalfLengthOnAnAsymmetricCurveAndKeepsTheEditorClickable() => WithWindow(decorator =>
    {
        var host = new Canvas { Background = Brushes.White };
        var first = new Border { Width = 24, Height = 20 };
        var last = new Border { Width = 24, Height = 20 };
        Place(host, first, "first", 18, 19);
        Place(host, last, "last", 240, 179);
        Links.SetPorts(first, [new Port { Id = "send", Side = Dock.Bottom }]);
        Links.SetPorts(last, [new Port { Id = "in", Side = Dock.Left }]);
        var link = new Link("first", "last").WithPorts("send", "in");
        Links.SetCurvature(host, .98);
        Links.SetConnections(host, [link]);
        var style = new LinkAppearance
        {
            Label = "Microphone and camera → recording channel",
            LabelOffset = new Vector(2, -4),
            LabelMaxWidth = 94,
            EndMarker = LinkMarker.Ring
        };
        Links.SetStyleResolver(host, _ => style);
        decorator.Child = host;
        var layer = GetAdorner(host);
        layer.Refresh();
        var route = layer.RouteAt(0)!.Value;
        var label = Links.GetLabel(host, link)!.Value;
        Assert.EndsWith("…", label.Text);
        Assert.True(label.Bounds.Width <= 104);
        var center = label.Bounds.TopLeft + (label.Bounds.BottomRight - label.Bounds.TopLeft) * .5;
        var samples = Enumerable.Range(0, 10001).Select(i => route.At(i / 10000.0)).ToArray();
        double total = samples.Skip(1).Select((p, i) => (p - samples[i]).Length).Sum();
        int at = 0;
        for (double remaining = total / 2; remaining > 0;)
        {
            ++at;
            remaining -= (samples[at] - samples[at - 1]).Length;
        }
        Assert.InRange((center - style.LabelOffset - samples[at]).Length, 0, 1);
        Assert.True((route.At(.5) - samples[at]).Length > 1);
        var editor = new TextBox { Width = 110, Height = 28, Text = "Type here" };
        Canvas.SetLeft(editor, center.X - 55);
        Canvas.SetTop(editor, center.Y - 14);
        host.Children.Add(editor);
        host.UpdateLayout();
        Assert.Null(Links.HitTest(host, center));
        Assert.False(Links.Session(host)!.SelectAt(center));
        Assert.False(layer.IsHitTestVisible);
        style.LabelOnlyWhenSelected = true;
        Links.InvalidateStyle(host, link);
        Assert.Null(Links.GetLabel(host, link));
        Links.SetSelectedLink(host, link);
        Assert.NotNull(Links.GetLabel(host, link));
    });
}
