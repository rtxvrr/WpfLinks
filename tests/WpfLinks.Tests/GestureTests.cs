// SPDX-License-Identifier: MPL-2.0
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Xunit;

namespace WpfLinks.Tests;

public partial class WindowTests
{
    [Fact]
    public Task UsesExactModifiersAndOptionalKeyAtMouseDown() => WithWindow(_ =>
    {
        var host = new Grid();
        bool Match(MouseButton button, ModifierKeys modifiers, Key down = Key.None)
            => Links.MatchesGesture(host, button, modifiers, key => key == down);

        Assert.True(Match(MouseButton.Left, ModifierKeys.Shift));
        Assert.False(Match(MouseButton.Left, ModifierKeys.Control | ModifierKeys.Shift));
        Assert.False(Match(MouseButton.Left, ModifierKeys.None));
        Links.SetModifiers(host, ModifierKeys.None);
        Assert.True(Match(MouseButton.Left, ModifierKeys.None));
        Links.SetModifiers(host, ModifierKeys.Control);
        Links.SetActivationKey(host, Key.K);
        Links.SetDragButton(host, MouseButton.Middle);
        Assert.False(Match(MouseButton.Middle, ModifierKeys.Control));
        Assert.False(Match(MouseButton.Left, ModifierKeys.Control, Key.K));
        Assert.True(Match(MouseButton.Middle, ModifierKeys.Control, Key.K));
        Assert.Throws<ArgumentException>(() => Links.SetActivationKey(host, Key.Escape));
    });

    [Fact]
    public Task UpdatesStyleWithoutRecreatingTheLine() => WithWindow(decorator =>
    {
        var host = new Canvas();
        Place(host, new BareEndpoint(), "a", 20, 40);
        Place(host, new BareEndpoint(), "b", 190, 110);
        Links.SetConnections(host, [new Link("a", "b")]);
        decorator.Child = host;
        var overlay = GetAdorner(host);
        var visual = (DrawingVisual)VisualTreeHelper.GetChild(overlay, 0);
        GeometryDrawing Drawing() => Assert.IsType<GeometryDrawing>(Assert.Single(visual.Drawing.Children));

        var first = Drawing();
        Assert.Equal(LinkShape.Bezier, Links.GetShape(host));
        Assert.Equal(2.25, first.Pen.Thickness);
        Links.SetThickness(host, 5);
        Links.SetStroke(host, Brushes.Coral);
        Links.SetShape(host, LinkShape.Straight);
        DrainDispatcher();
        Assert.Same(visual, VisualTreeHelper.GetChild(overlay, 0));
        Assert.Equal(5, Drawing().Pen.Thickness);
        Assert.Equal(Colors.Coral, ((SolidColorBrush)Drawing().Pen.Brush).Color);
        Assert.Throws<ArgumentException>(() => Links.SetCurvature(host, double.NaN));
        Assert.Throws<ArgumentException>(() => Links.SetThickness(host, -1));
    });
}
